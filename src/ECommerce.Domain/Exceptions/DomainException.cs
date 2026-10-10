namespace ECommerce.Domain.Exceptions;

/// <summary>
/// Thrown when a business rule of the domain is violated
/// (e.g. a product with a negative price).
/// </summary>
public sealed class DomainException(string message) : Exception(message);
