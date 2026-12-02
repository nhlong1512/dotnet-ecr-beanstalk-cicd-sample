namespace ECommerce.Application.Common.Exceptions;

/// <summary>
/// Thrown when credentials are missing or wrong; the API maps it to 401.
/// </summary>
public sealed class UnauthorizedException(string message) : Exception(message);
