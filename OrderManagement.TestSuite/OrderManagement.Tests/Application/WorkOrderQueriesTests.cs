using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Application.Services;
using OrderManagement.Application.Validators;
using OrderManagement.Domain.Entities;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.Tests.TestSupport;

namespace OrderManagement.Tests.Application;

public sealed class WorkOrderQueriesTests
{
    [Fact]
    public async Task GetQueries_ReturnMappedAndFilteredWorkOrders()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = new WorkOrderService(
            new WorkOrderRepository(database.Context),
            new TechnicianRepository(database.Context),
            new UnitOfWork(database.Context),
            new CreateWorkOrderRequestValidator(),
            new UpdateWorkOrderRequestValidator());
        var matching = WorkOrder.Create("Repair lobby lights", "Flickering", WorkOrderPriority.High);
        var other = WorkOrder.Create("Inspect HVAC", null, WorkOrderPriority.Medium);
        database.Context.WorkOrders.AddRange(matching, other);
        await database.Context.SaveChangesAsync();

        var all = await service.GetAllAsync();
        var found = await service.GetByIdAsync(matching.Id);
        var missing = await service.GetByIdAsync(Guid.NewGuid());
        var page = await service.GetPagedAsync(new WorkOrderQueryParameters(
            Status: WorkOrderStatus.Open, Priority: WorkOrderPriority.High, Search: "lobby", PageNumber: 1, PageSize: 10));

        Assert.Equal(2, all.Count);
        Assert.NotNull(found);
        Assert.Equal("Repair lobby lights", found.Title);
        Assert.Null(missing);
        Assert.Single(page.Items);
        Assert.Equal(matching.Id, page.Items[0].Id);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNullForMissingWorkOrder()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = new WorkOrderService(
            new WorkOrderRepository(database.Context),
            new TechnicianRepository(database.Context),
            new UnitOfWork(database.Context),
            new CreateWorkOrderRequestValidator(),
            new UpdateWorkOrderRequestValidator());

        var result = await service.UpdateAsync(Guid.NewGuid(), new UpdateWorkOrderRequest(
            "Repair door", null, WorkOrderStatus.Open, WorkOrderPriority.Low));

        Assert.Null(result);
    }
}
