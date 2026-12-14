using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.Tests.TestSupport;

namespace OrderManagement.Tests.Infrastructure;

public sealed class RepositoryTests
{
    [Fact]
    public async Task TechnicianRepository_PersistsValueObjectAndFindsByNormalizedEmail()
    {
        await using var database = await TestDatabase.CreateAsync();
        var repository = new TechnicianRepository(database.Context);
        var technician = Technician.Create("Sam Lee", " SAM@Example.COM ", null);
        repository.Add(technician);
        await database.Context.SaveChangesAsync();

        var found = await repository.GetByEmailAsync("SAM@example.com");

        Assert.NotNull(found);
        Assert.Equal(technician.Id, found.Id);
        Assert.Equal("sam@example.com", found.Email.Value);
        Assert.Equal("sam@example.com", await database.Context.Database
            .SqlQueryRaw<string>("SELECT \"Email\" AS \"Value\" FROM \"Technicians\"")
            .SingleAsync());
    }

    [Fact]
    public async Task TechnicianEmail_IsUniqueInDatabase()
    {
        await using var database = await TestDatabase.CreateAsync();
        database.Context.Technicians.AddRange(
            Technician.Create("Sam Lee", "sam@example.com", null),
            Technician.Create("Another Sam", "SAM@example.com", null));

        await Assert.ThrowsAsync<DbUpdateException>(() => database.Context.SaveChangesAsync());
    }

    [Fact]
    public async Task WorkOrderRepository_FiltersSearchAndClampsPaging()
    {
        await using var database = await TestDatabase.CreateAsync();
        database.Context.WorkOrders.AddRange(
            WorkOrder.Create("Repair lobby lights", "Flickering", WorkOrderPriority.High),
            WorkOrder.Create("Inspect HVAC", "Temperature", WorkOrderPriority.Medium),
            WorkOrder.Create("Replace lobby carpet", null, WorkOrderPriority.Low));
        await database.Context.SaveChangesAsync();
        var repository = new WorkOrderRepository(database.Context);

        var result = await repository.GetPagedAsync(new WorkOrderQueryParameters(
            Search: "lobby", PageNumber: 0, PageSize: 0));

        Assert.Equal(1, result.PageNumber);
        Assert.Equal(1, result.PageSize);
        Assert.Equal(2, result.TotalCount);
        Assert.Single(result.Items);
        Assert.Contains("lobby", result.Items[0].Title, StringComparison.OrdinalIgnoreCase);
        Assert.True(result.HasNextPage);
    }

    [Fact]
    public async Task TechnicianRepository_FiltersByStatusAndSearch()
    {
        await using var database = await TestDatabase.CreateAsync();
        var available = Technician.Create("Sam Lee", "sam@example.com", "HVAC");
        var inactive = Technician.Create("Alex Doe", "alex@example.com", "Electrical");
        inactive.Deactivate();
        database.Context.Technicians.AddRange(available, inactive);
        await database.Context.SaveChangesAsync();
        var repository = new TechnicianRepository(database.Context);

        var result = await repository.GetPagedAsync(new TechnicianQueryParameters(
            Status: TechnicianStatus.Inactive, Search: "Electrical", PageNumber: 1, PageSize: 10));

        Assert.Single(result.Items);
        Assert.Equal(inactive.Id, result.Items[0].Id);
        Assert.Equal(1, result.TotalCount);
    }
}
