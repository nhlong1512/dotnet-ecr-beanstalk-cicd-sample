using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

namespace ECommerce.WebApi.OpenApi;

public static class OpenApiExtensions
{
    private const string BearerSchemeName = "Bearer";

    /// <summary>
    /// Built-in OpenAPI document generator, served at /openapi/v1.json, describing every endpoint
    /// and how to authenticate with a JWT bearer token.
    /// </summary>
    public static IServiceCollection AddOpenApiDocumentation(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "ECommerce API",
                    Version = "v1",
                    Description = "Product catalogue and authentication API. " +
                                  "Protected endpoints require a JWT: call POST /api/auth/login, " +
                                  "then send the token as \"Authorization: Bearer {accessToken}\"."
                };

                // Declares the scheme once; Swagger UI shows it as the "Authorize" button.
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[BearerSchemeName] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Paste the accessToken returned by POST /api/auth/login (without the \"Bearer \" prefix). " +
                                  "Tokens expire after the configured lifetime and are rejected immediately after POST /api/auth/logout."
                };

                return Task.CompletedTask;
            });

            // Marks only [Authorize] endpoints as requiring the token (padlock icon), so public ones stay open.
            options.AddOperationTransformer((operation, context, _) =>
            {
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                var requiresAuth = metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any();

                if (requiresAuth)
                {
                    operation.Security ??= [];
                    operation.Security.Add(new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(BearerSchemeName, context.Document)] = []
                    });
                }

                return Task.CompletedTask;
            });
        });

        return services;
    }
}
