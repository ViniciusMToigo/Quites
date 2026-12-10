using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Quites.Application.Abstractions.Demo;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Abstractions.Security;
using Quites.Infrastructure.Persistence;
using Quites.Infrastructure.Persistence.Repositories;
using Quites.Infrastructure.Security;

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
        services.AddScoped<DemoSandbox>();
        services.AddScoped<IDemoSandbox>(provider => provider.GetRequiredService<DemoSandbox>());

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Issuer) && !string.IsNullOrWhiteSpace(o.Audience),
                "Jwt:Issuer and Jwt:Audience are required.")
            .ValidateOnStart();

        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, TokenService>();

        return services;
    }

    /// <summary>
    /// Applies pending migrations, and locks the fixed demo accounts of earlier versions
    /// (their password was public; see <see cref="DemoSandbox.LockLegacyDemoAccountsAsync"/>).
    /// </summary>
    public static async Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<QuitesDbContext>();
        await db.Database.MigrateAsync(cancellationToken);

        await scope.ServiceProvider.GetRequiredService<DemoSandbox>().LockLegacyDemoAccountsAsync(cancellationToken);
    }
}
