using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Quites.Auth.Api;

/// <summary>
/// Limits login and registration attempts per client IP, so nobody can try password after password
/// (or create accounts in bulk). Over the limit, the API answers 429 Too Many Requests.
/// </summary>
public static class AuthRateLimiting
{
    public const string PolicyName = "auth";

    /// <summary>Settings under "RateLimiting:Auth": PermitLimit requests per WindowSeconds.</summary>
    public static IServiceCollection AddAuthRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("RateLimiting:Auth");
        var permitLimit = section.GetValue("PermitLimit", defaultValue: 10);
        var window = TimeSpan.FromSeconds(section.GetValue("WindowSeconds", defaultValue: 60));

        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(PolicyName, httpContext => RateLimitPartition.GetFixedWindowLimiter(
                // Behind Render's proxy this is the real client IP (forwarded headers are enabled there).
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = window, QueueLimit = 0 }));

            // The body is left empty: UseStatusCodePages turns it into ProblemDetails like every other error.
            options.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }
                return ValueTask.CompletedTask;
            };
        });
    }
}
