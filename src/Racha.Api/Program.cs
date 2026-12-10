using Racha.Application;
using Racha.Infrastructure;
using Racha.Infrastructure.Persistence;
using Racha.Web.Common;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddRachaWebApi(builder.Configuration, "Racha API");

// The public demo account: its data is put back on startup and then once a day.
var resetDemoData = builder.Configuration.GetValue("Database:ResetDemoData", defaultValue: false);
if (resetDemoData)
{
    builder.Services.AddHostedService<DemoDataResetService>();
}

var app = builder.Build();

// This API owns the database schema: it applies migrations (and seeds demo data) on startup, always in
// Development, and in other environments when Database:MigrateOnStartup is true (the hosted deploy).
// The Auth API never does, so the two never race to migrate the same database.
var database = app.Configuration.GetSection("Database");
if (database.GetValue("MigrateOnStartup", defaultValue: app.Environment.IsDevelopment()))
{
    await app.Services.InitializeDatabaseAsync(
        seedDemoData: database.GetValue("SeedDemoData", defaultValue: app.Environment.IsDevelopment()),
        resetDemoData: resetDemoData);
}

app.UseRachaWebApi();

app.MapControllers();
app.MapHealthEndpoint();

await app.RunAsync();

/// <summary>Exposed so integration tests can host the API with WebApplicationFactory&lt;Program&gt;.</summary>
public partial class Program
{
}
