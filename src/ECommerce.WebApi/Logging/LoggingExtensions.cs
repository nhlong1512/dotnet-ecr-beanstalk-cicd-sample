using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace ECommerce.WebApi.Logging;

public static class LoggingExtensions
{
    private const string ConsoleTemplate =
        "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj} {TraceId}{NewLine}{Exception}";

    /// <summary>
    /// Replaces the default logging providers with Serilog.
    /// Every existing ILogger&lt;T&gt; call (our code, ASP.NET Core, EF Core) now flows through Serilog unchanged.
    /// Log levels come from the "Serilog" section of appsettings so they can change per environment;
    /// the sinks below are the same everywhere, so they live in code.
    /// </summary>
    public static IServiceCollection AddSerilogLogging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSerilog(
            (serviceProvider, logger) => logger
                .ReadFrom.Configuration(configuration)
                .ReadFrom.Services(serviceProvider)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", "ECommerce.Api")
                // Human-readable, one line per event, ending with the request's trace id.
                .WriteTo.Console(outputTemplate: ConsoleTemplate)
                // Machine-readable JSON (one event per line), a new file per day, the last 14 days kept.
                .WriteTo.File(
                    new CompactJsonFormatter(),
                    "logs/ecommerce-.json",
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 14),
            preserveStaticLogger: true);

        return services;
    }

    /// <summary>
    /// Writes one summary line per HTTP request (method, path, status, duration, user),
    /// instead of the several noisy lines ASP.NET Core logs by default.
    /// </summary>
    public static IApplicationBuilder UseSerilogRequestLoggingWithUser(this IApplicationBuilder app)
    {
        return app.UseSerilogRequestLogging(options =>
        {
            // Use the host's configured logger (console template + JSON file); without this the middleware
            // falls back to the static Log.Logger, which is only the startup console logger.
            options.Logger = app.ApplicationServices.GetRequiredService<Serilog.ILogger>();

            options.MessageTemplate =
                "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0} ms";

            // 5xx are already logged with their stack trace by GlobalExceptionHandler; this line is the summary.
            options.GetLevel = (httpContext, _, _) =>
                httpContext.Response.StatusCode >= StatusCodes.Status500InternalServerError
                    ? LogEventLevel.Error
                    : LogEventLevel.Information;

            // Runs after the request, so the JWT has been validated and HttpContext.User is populated.
            options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
            {
                var userId = httpContext.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
                if (userId is not null)
                {
                    diagnosticContext.Set("UserId", userId);
                }
            };
        });
    }
}
