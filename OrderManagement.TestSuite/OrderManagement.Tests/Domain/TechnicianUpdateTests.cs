using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.Tests.Domain;

public sealed class TechnicianUpdateTests
{
    [Fact]
    public void Update_ChangesDetailsAndStatus()
    {
        var technician = Technician.Create("Sam Lee", "sam@example.com", "HVAC");

        technician.Update(" Samuel Lee ", " SAMUEL@Example.COM ", " Electrical ", TechnicianStatus.Busy);

        Assert.Equal("Samuel Lee", technician.FullName);
        Assert.Equal("samuel@example.com", technician.Email.Value);
        Assert.Equal("Electrical", technician.Specialty);
        Assert.Equal(TechnicianStatus.Busy, technician.Status);
        Assert.NotNull(technician.UpdatedAt);
    }

    [Fact]
    public void Update_DoesNotPartiallyMutateWhenStatusIsInvalid()
    {
        var technician = Technician.Create("Sam Lee", "sam@example.com", "HVAC");

        Assert.Throws<DomainException>(() => technician.Update(
            "Alex Doe", "alex@example.com", "Electrical", (TechnicianStatus)999));

        Assert.Equal("Sam Lee", technician.FullName);
        Assert.Equal("sam@example.com", technician.Email.Value);
        Assert.Equal("HVAC", technician.Specialty);
        Assert.Equal(TechnicianStatus.Available, technician.Status);
        Assert.Null(technician.UpdatedAt);
    }

    [Fact]
    public void Update_DoesNotPartiallyMutateInactiveTechnicianWhenBusyTransitionIsRejected()
    {
        var technician = Technician.Create("Sam Lee", "sam@example.com", "HVAC");
        technician.Deactivate();

        Assert.Throws<DomainException>(() => technician.Update(
            "Alex Doe", "alex@example.com", "Electrical", TechnicianStatus.Busy));

        Assert.Equal("Sam Lee", technician.FullName);
        Assert.Equal("sam@example.com", technician.Email.Value);
        Assert.Equal("HVAC", technician.Specialty);
        Assert.Equal(TechnicianStatus.Inactive, technician.Status);
    }
}
