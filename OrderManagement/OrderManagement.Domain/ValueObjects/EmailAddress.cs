using System.Net.Mail;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.Domain.ValueObjects;

public sealed record EmailAddress
{
    private EmailAddress()
    {
    }

    private EmailAddress(string value)
    {
        Value = value;
    }

    public string Value { get; private set; } = string.Empty;

    public static EmailAddress Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Technician email is required.");

        var normalizedValue = value.Trim().ToLowerInvariant();

        try
        {
            var parsedAddress = new MailAddress(normalizedValue);
            if (!string.Equals(parsedAddress.Address, normalizedValue, StringComparison.OrdinalIgnoreCase))
                throw new DomainException("Technician email must be a valid email address.");

            return new EmailAddress(parsedAddress.Address.ToLowerInvariant());
        }
        catch (FormatException)
        {
            throw new DomainException("Technician email must be a valid email address.");
        }
    }
}
