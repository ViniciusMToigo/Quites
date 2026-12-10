using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Quites.Infrastructure.Persistence;

/// <summary>
/// Used only by the `dotnet ef` tools, so migrations can be created from this project alone
/// without starting an API. Defaults to the docker-compose database.
/// </summary>
public sealed class QuitesDbContextFactory : IDesignTimeDbContextFactory<QuitesDbContext>
{
    private const string LocalConnectionString =
        "Host=localhost;Port=5432;Database=quites;Username=quites;Password=quites_dev_password";

    public QuitesDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("QUITES_CONNECTION_STRING") ?? LocalConnectionString;

        var builder = new DbContextOptionsBuilder<QuitesDbContext>();
        builder.UseQuitesPostgres(connectionString);

        return new QuitesDbContext(builder.Options, TimeProvider.System);
    }
}
