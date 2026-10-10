namespace ECommerce.WebApi.ExceptionHandling;

public static class ErrorHandlingExtensions
{
    /// <summary>
    /// Every error response, whether it comes from an exception or from the framework itself,
    /// uses the RFC 9457 ProblemDetails shape with the same extra fields: instance, traceId and code.
    /// </summary>
    public static IServiceCollection AddErrorHandling(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                var request = context.HttpContext.Request;
                context.ProblemDetails.Instance ??= $"{request.Method} {request.Path}";

                if (!context.ProblemDetails.Extensions.ContainsKey("code"))
                {
                    context.ProblemDetails.Extensions["code"] = ErrorCodes.FromProblem(context.ProblemDetails);
                }
            };
        });

        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }
}
