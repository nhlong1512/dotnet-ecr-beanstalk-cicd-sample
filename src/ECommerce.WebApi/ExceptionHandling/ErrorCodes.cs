using Microsoft.AspNetCore.Mvc;

namespace ECommerce.WebApi.ExceptionHandling;

/// <summary>
/// Machine-readable error codes returned in the "code" field of every ProblemDetails response,
/// so clients can branch on a stable value instead of parsing "title" or "detail".
/// </summary>
public static class ErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string BusinessRuleViolation = "BUSINESS_RULE_VIOLATION";
    public const string InvalidRequest = "INVALID_REQUEST";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string Forbidden = "FORBIDDEN";
    public const string NotFound = "NOT_FOUND";
    public const string MethodNotAllowed = "METHOD_NOT_ALLOWED";
    public const string Conflict = "CONFLICT";
    public const string UnsupportedMediaType = "UNSUPPORTED_MEDIA_TYPE";
    public const string InternalError = "INTERNAL_ERROR";

    /// <summary>
    /// Default code for responses the framework produces on its own
    /// (401 from the JWT middleware, 404 for unknown routes, 400 from model binding, ...).
    /// </summary>
    public static string FromProblem(ProblemDetails problem) => problem switch
    {
        ValidationProblemDetails => ValidationFailed,
        { Status: StatusCodes.Status400BadRequest } => InvalidRequest,
        { Status: StatusCodes.Status401Unauthorized } => Unauthorized,
        { Status: StatusCodes.Status403Forbidden } => Forbidden,
        { Status: StatusCodes.Status404NotFound } => NotFound,
        { Status: StatusCodes.Status405MethodNotAllowed } => MethodNotAllowed,
        { Status: StatusCodes.Status409Conflict } => Conflict,
        { Status: StatusCodes.Status415UnsupportedMediaType } => UnsupportedMediaType,
        _ => InternalError
    };
}
