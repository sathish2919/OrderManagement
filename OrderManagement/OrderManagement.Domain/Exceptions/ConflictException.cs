// OrderManagement.Domain/Exceptions/ConflictException.cs
namespace OrderManagement.Domain.Exceptions;

public sealed class ConflictException(string message) : DomainException(message);
