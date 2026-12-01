using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

namespace WebApp.Configuration;

public static class ApiConfiguration
{
    public const string RateLimitPolicy = "api";

    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        services.AddControllers()
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.AddProblemDetails();

        var permitLimit = int.Parse(RequiredEnvironment.Get("RATE_LIMIT_PERMIT_LIMIT"));
        var window = TimeSpan.FromSeconds(int.Parse(RequiredEnvironment.Get("RATE_LIMIT_WINDOW_SECONDS")));
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            // One window per signed-in user (token sub), falling back to the client address.
            options.AddPolicy(RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = window }));
        });
        return services;
    }

    // API requests get ProblemDetails for exceptions and for empty 401/403/429 responses; Razor pages keep /Error.
    public static IApplicationBuilder UseApiProblemDetails(this IApplicationBuilder app) =>
        app.UseWhen(context => context.Request.Path.StartsWithSegments("/api"), api =>
        {
            api.UseExceptionHandler();
            api.UseStatusCodePages();
        });
}
