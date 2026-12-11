using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Quites.Application.Abstractions.Demo;
using Quites.Application.Abstractions.Email;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Abstractions.Security;
using Quites.Infrastructure.Email;
using Quites.Infrastructure.Persistence;
using Quites.Infrastructure.Persistence.Repositories;
using Quites.Infrastructure.Security;
using Quites.Infrastructure.Storage;
using Quites.Application.Abstractions.Storage;

namespace Quites.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Quites";

    /// <summary>Registers persistence (EF Core + PostgreSQL), repositories, password hashing and JWT issuing.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

        services.AddSingleton(TimeProvider.System);

        services.AddDbContext<QuitesDbContext>(options => options.UseQuitesPostgres(connectionString));
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<QuitesDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IGroupRepository, GroupRepository>();
        services.AddScoped<IExpenseRepository, ExpenseRepository>();
        services.AddScoped<ISettlementRepository, SettlementRepository>();
        services.AddScoped<IOneTimeCodeRepository, OneTimeCodeRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<DemoAssets>();
        services.AddScoped<DemoSandbox>();
        services.AddScoped<IDemoSandbox>(provider => provider.GetRequiredService<DemoSandbox>());

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Issuer) && !string.IsNullOrWhiteSpace(o.Audience),
                "Jwt:Issuer and Jwt:Audience are required.")
            .ValidateOnStart();

        services.AddEmail(configuration);
        services.AddFileStorage(configuration);

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, TokenService>();

        return services;
    }

    /// <summary>Brevo when an API key is configured; otherwise e-mails only go to the log.</summary>
    private static void AddEmail(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(EmailOptions.SectionName);
        services.AddOptions<EmailOptions>().Bind(section);
        services.AddOptions<AppOptions>().Bind(configuration.GetSection(AppOptions.SectionName));
        services.AddSingleton<IAppLinks, AppLinks>();

        if (string.IsNullOrWhiteSpace(section[nameof(EmailOptions.BrevoApiKey)]))
        {
            services.AddSingleton<IEmailSender, LoggingEmailSender>();
        }
        else
        {
            services.AddHttpClient<IEmailSender, BrevoEmailSender>(client =>
            {
                client.BaseAddress = new Uri(BrevoEmailSender.BaseAddress);
                client.Timeout = TimeSpan.FromSeconds(15);
            });
        }
    }

    /// <summary>Cloudflare R2 when its keys are configured, else a local folder if set, else none.</summary>
    private static void AddFileStorage(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(FileStorageOptions.SectionName);
        services.AddOptions<FileStorageOptions>().Bind(section);
        var options = section.Get<FileStorageOptions>() ?? new FileStorageOptions();

        if (options.HasR2)
        {
            services.AddSingleton<IFileStorage, R2FileStorage>();
        }
        else if (!string.IsNullOrWhiteSpace(options.LocalPath))
        {
            services.AddSingleton<IFileStorage, LocalFileStorage>();
        }
        else
        {
            services.AddSingleton<IFileStorage, UnavailableFileStorage>();
        }
    }

    /// <summary>Applies pending migrations.</summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<QuitesDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
