using Racha.Application;
using Racha.Auth.Api;
using Racha.Infrastructure;
using Racha.Web.Common;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddRachaWebApi(builder.Configuration, "Racha Auth API");
builder.Services.AddAuthRateLimiting(builder.Configuration);

var app = builder.Build();

app.UseRachaWebApi();
app.UseRateLimiter();

app.MapControllers();
app.MapHealthEndpoint();

await app.RunAsync();

/// <summary>Exposed so integration tests can host the API with WebApplicationFactory&lt;Program&gt;.</summary>
public partial class Program
{
}
