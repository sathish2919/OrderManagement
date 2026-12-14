using FluentValidation;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.Services;
using OrderManagement.Application.Validators;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Exceptions;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.Tests.TestSupport;

namespace OrderManagement.Tests.Application;

public sealed class WorkOrderServiceTests
{
    [Fact]
    public async Task CreateAsync_CreatesUnassignedOpenOrder()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);

        var created = await service.CreateAsync(new CreateWorkOrderRequest("Repair door", "Sticking", WorkOrderPriority.High, null));

        Assert.Equal(WorkOrderStatus.Open, created.Status);
        Assert.Null(created.TechnicianId);
        Assert.Null(created.AssignedTo);
        Assert.Equal(1, await database.Context.WorkOrders.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_AssignsTechnicianAndMarksThemBusy()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);
        var technician = Technician.Create("Sam Lee", "sam@example.com", null);
        database.Context.Technicians.Add(technician);
        await database.Context.SaveChangesAsync();

        var created = await service.CreateAsync(new CreateWorkOrderRequest("Repair door", null, WorkOrderPriority.High, technician.Id));

        Assert.Equal(WorkOrderStatus.InProgress, created.Status);
        Assert.Equal(technician.Id, created.TechnicianId);
        Assert.Equal("Sam Lee", created.AssignedTo);
        Assert.Equal(TechnicianStatus.Busy, technician.Status);
    }

    [Fact]
    public async Task CreateAsync_RejectsMissingOrInactiveTechnician()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);
        var inactive = Technician.Create("Sam Lee", "sam@example.com", null);
        inactive.Deactivate();
        database.Context.Technicians.Add(inactive);
        await database.Context.SaveChangesAsync();

        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync(
            new CreateWorkOrderRequest("Repair door", null, WorkOrderPriority.Low, Guid.NewGuid())));
        await Assert.ThrowsAsync<DomainException>(() => service.CreateAsync(
            new CreateWorkOrderRequest("Repair window", null, WorkOrderPriority.Low, inactive.Id)));
    }

    [Fact]
    public async Task CreateAsync_RejectsInvalidRequest()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(
            new CreateWorkOrderRequest("", null, (WorkOrderPriority)999, null)));
    }

    [Fact]
    public async Task AssignTechnicianAsync_ReassignsAndReleasesPreviousTechnician()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);
        var previous = Technician.Create("Sam Lee", "sam@example.com", null);
        var next = Technician.Create("Alex Doe", "alex@example.com", null);
        database.Context.Technicians.AddRange(previous, next);
        var order = WorkOrder.Create("Repair door", null, WorkOrderPriority.Medium);
        order.AssignTechnician(previous.Id, previous.FullName);
        previous.MarkBusy();
        database.Context.WorkOrders.Add(order);
        await database.Context.SaveChangesAsync();

        var updated = await service.AssignTechnicianAsync(order.Id, next.Id);

        Assert.NotNull(updated);
        Assert.Equal(next.Id, updated.TechnicianId);
        Assert.Equal(TechnicianStatus.Available, previous.Status);
        Assert.Equal(TechnicianStatus.Busy, next.Status);
    }

    [Fact]
    public async Task UnassignTechnicianAsync_ReopensOrderAndMakesTechnicianAvailable()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);
        var technician = Technician.Create("Sam Lee", "sam@example.com", null);
        var order = WorkOrder.Create("Repair door", null, WorkOrderPriority.Medium);
        order.AssignTechnician(technician.Id, technician.FullName);
        technician.MarkBusy();
        database.Context.AddRange(technician, order);
        await database.Context.SaveChangesAsync();

        var updated = await service.UnassignTechnicianAsync(order.Id);

        Assert.NotNull(updated);
        Assert.Equal(WorkOrderStatus.Open, updated.Status);
        Assert.Null(updated.TechnicianId);
        Assert.Equal(TechnicianStatus.Available, technician.Status);
    }

    [Fact]
    public async Task UnassignTechnicianAsync_LeavesTechnicianBusyWhenAnotherActiveOrderRemains()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);
        var technician = Technician.Create("Sam Lee", "sam@example.com", null);
        var first = WorkOrder.Create("Repair door", null, WorkOrderPriority.Low);
        first.AssignTechnician(technician.Id, technician.FullName);
        var second = WorkOrder.Create("Repair window", null, WorkOrderPriority.High);
        second.AssignTechnician(technician.Id, technician.FullName);
        technician.MarkBusy();
        database.Context.AddRange(technician, first, second);
        await database.Context.SaveChangesAsync();

        await service.UnassignTechnicianAsync(first.Id);

        Assert.Equal(TechnicianStatus.Busy, technician.Status);
        Assert.Equal(WorkOrderStatus.InProgress, second.Status);
    }

    [Fact]
    public async Task UpdateAsync_CompletingLastActiveOrderMakesTechnicianAvailable()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);
        var technician = Technician.Create("Sam Lee", "sam@example.com", null);
        var order = WorkOrder.Create("Repair door", null, WorkOrderPriority.Low);
        order.AssignTechnician(technician.Id, technician.FullName);
        technician.MarkBusy();
        database.Context.AddRange(technician, order);
        await database.Context.SaveChangesAsync();

        var updated = await service.UpdateAsync(order.Id,
            new UpdateWorkOrderRequest(order.Title, order.Description, WorkOrderStatus.Completed, order.Priority));

        Assert.NotNull(updated);
        Assert.Equal(WorkOrderStatus.Completed, updated.Status);
        Assert.Equal(TechnicianStatus.Available, technician.Status);
    }

    [Fact]
    public async Task DeleteAsync_ReleasesTechnicianAndReturnsFalseForMissingOrder()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);
        var technician = Technician.Create("Sam Lee", "sam@example.com", null);
        var order = WorkOrder.Create("Repair door", null, WorkOrderPriority.Low);
        order.AssignTechnician(technician.Id, technician.FullName);
        technician.MarkBusy();
        database.Context.AddRange(technician, order);
        await database.Context.SaveChangesAsync();

        Assert.False(await service.DeleteAsync(Guid.NewGuid()));
        Assert.True(await service.DeleteAsync(order.Id));
        Assert.Equal(TechnicianStatus.Available, technician.Status);
        Assert.Null(await database.Context.WorkOrders.FindAsync(order.Id));
    }

    private static WorkOrderService CreateService(AppDbContext context) => new(
        new WorkOrderRepository(context),
        new TechnicianRepository(context),
        new UnitOfWork(context),
        new CreateWorkOrderRequestValidator(),
        new UpdateWorkOrderRequestValidator());
}
