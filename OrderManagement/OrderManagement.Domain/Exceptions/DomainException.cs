// OrderManagement.Domain/Exceptions/DomainException.cs
namespace OrderManagement.Domain.Exceptions;

public class DomainException(string message) : Exception(message);
