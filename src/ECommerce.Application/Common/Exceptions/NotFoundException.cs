namespace ECommerce.Application.Common.Exceptions;

/// <summary>
/// Thrown when a requested resource does not exist; the API maps it to 404.
/// </summary>
public sealed class NotFoundException(string resourceName, object key)
    : Exception($"{resourceName} with id '{key}' was not found.");
