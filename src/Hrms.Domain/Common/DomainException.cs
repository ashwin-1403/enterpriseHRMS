namespace Hrms.Domain.Common;

/// <summary>Raised when an operation would violate a business rule.</summary>
public class DomainException(string message) : Exception(message);
