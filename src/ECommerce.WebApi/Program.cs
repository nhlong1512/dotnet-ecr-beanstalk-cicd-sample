using ECommerce.Application;
using ECommerce.Infrastructure;
using ECommerce.WebApi.Authentication;
using ECommerce.WebApi.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication();

builder.Services.AddControllers();

builder.Services.AddOpenApiDocumentation();

var app = builder.Build();

// Configure the HTTP request pipeline.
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
}

app.UseHttpsRedirection();

// Authentication reads the bearer token into HttpContext.User; authorization then checks [Authorize].
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
