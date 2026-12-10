using Quites.Application;
using Quites.Infrastructure;
using Quites.Infrastructure.Persistence;
using Quites.Web.Common;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddQuitesWebApi(builder.Configuration, "Quites API");

// Deletes the demo copies of visitors who left without logging out.
builder.Services.AddHostedService<DemoSandboxCleanupService>();

var app = builder.Build();

// This API owns the database schema: it applies migrations on startup, always in Development, and in
// other environments when Database:MigrateOnStartup is true (the hosted deploy).
// The Auth API never does, so the two never race to migrate the same database.
if (app.Configuration.GetValue("Database:MigrateOnStartup", defaultValue: app.Environment.IsDevelopment()))
{
    await app.Services.InitializeDatabaseAsync();
}

app.UseQuitesWebApi();

app.MapControllers();
app.MapHealthEndpoint();

await app.RunAsync();

/// <summary>Exposed so integration tests can host the API with WebApplicationFactory&lt;Program&gt;.</summary>
public partial class Program
{
}
