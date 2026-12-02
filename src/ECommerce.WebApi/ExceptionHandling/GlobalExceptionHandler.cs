using System.Text.Json;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.WebApi.ExceptionHandling;

/// <summary>
/// Turns every unhandled exception into an RFC 9457 ProblemDetails response and logs it exactly once,
/// so controllers and services never need try/catch to produce error responses.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // The client went away; there is nobody to answer and nothing went wrong on our side.
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request {Method} {Path} was cancelled by the client",
                httpContext.Request.Method, httpContext.Request.Path);
            httpContext.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            return true;
        }

        var problemDetails = CreateProblemDetails(exception);
        var statusCode = problemDetails.Status!.Value;

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            // Full exception with stack trace; the client only gets the traceId to quote.
            logger.LogError(exception, "Unhandled exception for {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            // Client mistakes are expected traffic; keep them out of the error log.
            logger.LogInformation("Request {Method} {Path} failed with {StatusCode} {Code}: {Message}",
                httpContext.Request.Method, httpContext.Request.Path, statusCode,
                problemDetails.Extensions["code"], exception.Message);
        }

        // Status and headers are already on the wire (e.g. while streaming a body), so they can't be replaced.
        // Returning false lets the server abort the response instead of throwing a second exception here.
        if (httpContext.Response.HasStarted)
        {
            return false;
        }

        httpContext.Response.StatusCode = statusCode;

        // Fills in the default type/title for the status code and adds instance + traceId (see AddErrorHandling).
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception
        });
    }

    // The single exception-to-HTTP table. List only exceptions the code actually throws.
    private static ProblemDetails CreateProblemDetails(Exception exception) => exception switch
    {
        ValidationException validation => WithCode(
            new ValidationProblemDetails(ToErrorDictionary(validation)) { Status = StatusCodes.Status400BadRequest },
            ErrorCodes.ValidationFailed),
        DomainException => Problem(StatusCodes.Status400BadRequest, ErrorCodes.BusinessRuleViolation, exception.Message),
        // Malformed or oversized request the server could not read (e.g. 400, 413); keep its status code.
        BadHttpRequestException badRequest => Problem(badRequest.StatusCode, ErrorCodes.InvalidRequest,
            "The request could not be read."),
        UnauthorizedException => Problem(StatusCodes.Status401Unauthorized, ErrorCodes.Unauthorized, exception.Message),
        NotFoundException => Problem(StatusCodes.Status404NotFound, ErrorCodes.NotFound, exception.Message),
        ConflictException => Problem(StatusCodes.Status409Conflict, ErrorCodes.Conflict, exception.Message),
        // Anything else is a bug or an infrastructure failure: never leak its message to the client.
        _ => Problem(StatusCodes.Status500InternalServerError, ErrorCodes.InternalError,
            "An unexpected error occurred. Quote the traceId when reporting this issue.")
    };

    private static ProblemDetails Problem(int status, string code, string detail) =>
        WithCode(new ProblemDetails { Status = status, Detail = detail }, code);

    private static ProblemDetails WithCode(ProblemDetails problem, string code)
    {
        problem.Extensions["code"] = code;
        return problem;
    }

    // Same shape as ASP.NET's own model-binding errors, with camelCase keys matching the JSON body ("email", not "Email").
    private static Dictionary<string, string[]> ToErrorDictionary(ValidationException exception) =>
        exception.Errors
            .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
}
