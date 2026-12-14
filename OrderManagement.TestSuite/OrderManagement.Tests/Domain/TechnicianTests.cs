using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.Tests.Domain;

public sealed class TechnicianTests
{
    [Fact]
    public void Create_NormalizesDataAndStartsAvailable()
    {
        var technician = Technician.Create("  Sam Lee  ", " SAM@Example.COM ", "  HVAC  ");

        Assert.NotEqual(Guid.Empty, technician.Id);
        Assert.Equal("Sam Lee", technician.FullName);
        Assert.Equal("sam@example.com", technician.Email.Value);
        Assert.Equal("HVAC", technician.Specialty);
        Assert.Equal(TechnicianStatus.Available, technician.Status);
        Assert.Null(technician.UpdatedAt);
    }

    [Theory]
    [InlineData("", "sam@example.com")]
    [InlineData("Sam Lee", "bad-address")]
    public void Create_RejectsInvalidRequiredData(string fullName, string email)
    {
        Assert.Throws<DomainException>(() => Technician.Create(fullName, email, null));
    }

    [Fact]
    public void UpdateDetails_NormalizesData()
    {
        var technician = Technician.Create("Sam Lee", "sam@example.com", null);

        technician.UpdateDetails("  Samuel Lee ", " SAMUEL@Example.COM ", " Electrical ");

        Assert.Equal("Samuel Lee", technician.FullName);
        Assert.Equal("samuel@example.com", technician.Email.Value);
        Assert.Equal("Electrical", technician.Specialty);
        Assert.NotNull(technician.UpdatedAt);
    }

    [Fact]
    public void InactiveTechnician_CannotBecomeBusyOrAvailableWithoutActivation()
    {
        var technician = Technician.Create("Sam Lee", "sam@example.com", null);
        technician.Deactivate();

        Assert.Throws<DomainException>(() => technician.MarkBusy());
        Assert.Throws<DomainException>(() => technician.MarkAvailable());

        technician.Activate();

        Assert.Equal(TechnicianStatus.Available, technician.Status);
    }

    [Fact]
    public void ChangeStatus_RejectsUndefinedValue()
    {
        var technician = Technician.Create("Sam Lee", "sam@example.com", null);

        Assert.Throws<DomainException>(() => technician.ChangeStatus((TechnicianStatus)999));
    }
}
