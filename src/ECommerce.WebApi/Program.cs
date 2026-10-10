using ECommerce.Application;
using ECommerce.Infrastructure;
using ECommerce.WebApi.Authentication;
using ECommerce.WebApi.ExceptionHandling;
using ECommerce.WebApi.Logging;
using ECommerce.WebApi.OpenApi;
using Serilog;

// Minimal console logger for the process itself: startup failures (e.g. a missing Jwt:SigningKey) and shutdown.
// Request and application logs go through the appsettings-based logger registered by AddSerilogLogging.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Add services to the container.

    builder.Services.AddSerilogLogging(builder.Configuration);
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddJwtAuthentication();
    builder.Services.AddErrorHandling();

    builder.Services.AddControllers();

    builder.Services.AddOpenApiDocumentation();

    var app = builder.Build();

    // Before accepting requests; a no-op unless Database:MigrateOnStartup is true (Docker Compose sets it).
    await app.Services.MigrateDatabaseIfEnabledAsync(app.Configuration);

    // Configure the HTTP request pipeline.

    // Outermost, so the summary line sees the final status code, including errors turned into ProblemDetails below.
    app.UseSerilogRequestLoggingWithUser();
    // Catches exceptions thrown by everything registered after it.
    app.UseExceptionHandler();
    // Gives body-less error responses (e.g. 401 from the JWT middleware) the same ProblemDetails body.
    app.UseStatusCodePages();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();

        // Swagger UI at /swagger, rendering the document generated above.
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "ECommerce API v1");
            // Keeps the token entered in "Authorize" across page reloads.
            options.EnablePersistAuthorization();
        });

        // Opening the bare host (e.g. http://localhost:5080) lands on Swagger UI; hidden from the OpenAPI document.
        app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
    }

    app.UseHttpsRedirection();

    // Authentication reads the bearer token into HttpContext.User; authorization then checks [Authorize].
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    app.Run();
    return 0;
}
// HostAbortedException is how "dotnet ef" stops the app after reading its services; it isn't a failure.
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
    // Non-zero exit code so Docker, CI or a process manager sees the failure.
    return 1;
}
finally
{
    // Flushes the startup logger; the host flushes its own logger (console + file sinks) when it is disposed.
    Log.Information("Shutting down");
    Log.CloseAndFlush();
}
