using System.Threading.RateLimiting;

namespace PetFeeder.Api.Infrastructure.Security;

public static class RateLimitSetup
{
    /// <summary>
    /// Keeps one user from slowing the app down for everyone. Without a valid token a request is refused anyway,
    /// before it costs any work.
    /// </summary>
    public static void AddUserRateLimit(this IServiceCollection services, int requestsPerMinute) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                context.User.FindFirst("sub") is { Value: var user }
                    ? RateLimitPartition.GetFixedWindowLimiter(user, _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = requestsPerMinute,
                        Window = TimeSpan.FromMinutes(1)
                    })
                    : RateLimitPartition.GetNoLimiter("anyone"));
        });
}
