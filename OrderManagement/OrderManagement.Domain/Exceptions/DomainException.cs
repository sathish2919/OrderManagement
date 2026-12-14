// OrderManagement.Domain/Exceptions/DomainException.cs
namespace OrderManagement.Domain.Exceptions;

public sealed class DomainException(string message) : Exception(message);
