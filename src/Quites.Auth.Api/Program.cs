using Quites.Application;
using Quites.Auth.Api;
using Quites.Infrastructure;
using Quites.Web.Common;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddQuitesWebApi(builder.Configuration, "Quites Auth API");
builder.Services.AddAuthRateLimiting(builder.Configuration);

var app = builder.Build();

app.UseQuitesWebApi();
app.UseRateLimiter();

app.MapControllers();
app.MapHealthEndpoint();

await app.RunAsync();

/// <summary>Exposed so integration tests can host the API with WebApplicationFactory&lt;Program&gt;.</summary>
public partial class Program
{
}
