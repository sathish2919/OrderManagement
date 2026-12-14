using OrderManagement.Domain.Exceptions;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Tests.Domain;

public sealed class EmailAddressTests
{
    [Fact]
    public void Create_TrimsAndNormalizesAddress()
    {
        var address = EmailAddress.Create("  Tech@Example.COM  ");

        Assert.Equal("tech@example.com", address.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-an-email")]
    [InlineData("Display Name <person@example.com>")]
    public void Create_RejectsInvalidAddress(string value)
    {
        Assert.Throws<DomainException>(() => EmailAddress.Create(value));
    }

    [Fact]
    public void EqualAddresses_AreValueEqual()
    {
        Assert.Equal(EmailAddress.Create("A@Example.com"), EmailAddress.Create(" a@example.COM "));
    }
}
