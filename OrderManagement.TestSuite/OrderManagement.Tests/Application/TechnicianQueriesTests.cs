using OrderManagement.Application.QueryParameters;
using OrderManagement.Application.Services;
using OrderManagement.Application.Validators;
using OrderManagement.Domain.Entities;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.Tests.TestSupport;

namespace OrderManagement.Tests.Application;

public sealed class TechnicianQueriesTests
{
    [Fact]
    public async Task GetQueries_ReturnMappedAndPagedTechnicians()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = new TechnicianService(
            new TechnicianRepository(database.Context),
            new UnitOfWork(database.Context),
            new CreateTechnicianRequestValidator(),
            new UpdateTechnicianRequestValidator());
        var first = Technician.Create("Sam Lee", "sam@example.com", "HVAC");
        var second = Technician.Create("Alex Doe", "alex@example.com", "Electrical");
        database.Context.Technicians.AddRange(first, second);
        await database.Context.SaveChangesAsync();

        var all = await service.GetAllAsync();
        var found = await service.GetByIdAsync(first.Id);
        var missing = await service.GetByIdAsync(Guid.NewGuid());
        var page = await service.GetPagedAsync(new TechnicianQueryParameters(Search: "Sam", PageNumber: 1, PageSize: 1));

        Assert.Equal(2, all.Count);
        Assert.NotNull(found);
        Assert.Equal("sam@example.com", found.Email);
        Assert.Null(missing);
        Assert.Single(page.Items);
        Assert.Equal(first.Id, page.Items[0].Id);
        Assert.Equal(1, page.TotalCount);
    }
}
