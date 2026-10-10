namespace ECommerce.Application.Common.Exceptions;

/// <summary>
/// Thrown when a request clashes with existing data (e.g. an email that is already registered); the API maps it to 409.
/// </summary>
public sealed class ConflictException(string message) : Exception(message);
