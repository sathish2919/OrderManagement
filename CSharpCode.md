# C# Source Code

Complete contents of the repository's tracked C# files.

## OrderManagement.TestSuite/OrderManagement.Tests/Api/TechniciansControllerTests.cs

````csharp
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using OrderManagement.Api.Controllers;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Tests.Api;

public sealed class TechniciansControllerTests
{
    [Fact]
    public async Task GetById_ReturnsNotFoundWhenServiceReturnsNull()
    {
        var service = Substitute.For<ITechnicianService>();
        var id = Guid.NewGuid();
        service.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns((TechnicianResponse?)null);

        var result = await new TechniciansController(service).GetById(id, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Create_ReturnsCreatedLocationAndResponse()
    {
        var service = Substitute.For<ITechnicianService>();
        var request = new CreateTechnicianRequest("Sam Lee", "sam@example.com", "HVAC");
        var response = new TechnicianResponse(
            Guid.NewGuid(), "Sam Lee", "sam@example.com", "HVAC", TechnicianStatus.Available,
            DateTime.UnixEpoch, null);
        service.CreateAsync(request, Arg.Any<CancellationToken>()).Returns(response);

        var result = await new TechniciansController(service).Create(request, CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(TechniciansController.GetById), created.ActionName);
        Assert.Equal(response.Id, created.RouteValues!["id"]);
        Assert.Same(response, created.Value);
    }

    [Fact]
    public async Task UpdateStatus_ReturnsNotFoundWhenTechnicianDoesNotExist()
    {
        var service = Substitute.For<ITechnicianService>();
        service.UpdateStatusAsync(Arg.Any<Guid>(), Arg.Any<TechnicianStatus>(), Arg.Any<CancellationToken>())
            .Returns((TechnicianResponse?)null);

        var result = await new TechniciansController(service).UpdateStatus(
            Guid.NewGuid(), new UpdateTechnicianStatusRequest(TechnicianStatus.Busy), CancellationToken.None);

        Assert.IsType<NotFoundResult>(result.Result);
    }
}
````

## OrderManagement.TestSuite/OrderManagement.Tests/Api/WorkOrdersControllerTests.cs

````csharp
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using OrderManagement.Api.Controllers;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Tests.Api;

public sealed class WorkOrdersControllerTests
{
    [Fact]
    public async Task GetById_ReturnsNotFoundWhenServiceReturnsNull()
    {
        var service = Substitute.For<IWorkOrderService>();
        var id = Guid.NewGuid();
        service.GetByIdAsync(id, Arg.Any<CancellationToken>()).Returns((WorkOrderResponse?)null);

        var result = await new WorkOrdersController(service).GetById(id, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Create_ReturnsCreatedLocationAndResponse()
    {
        var service = Substitute.For<IWorkOrderService>();
        var request = new CreateWorkOrderRequest("Repair door", null, WorkOrderPriority.High, null);
        var response = new WorkOrderResponse(
            Guid.NewGuid(), "Repair door", null, WorkOrderStatus.Open, WorkOrderPriority.High,
            null, null, DateTime.UnixEpoch, null);
        service.CreateAsync(request, Arg.Any<CancellationToken>()).Returns(response);

        var result = await new WorkOrdersController(service).Create(request, CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(WorkOrdersController.GetById), created.ActionName);
        Assert.Equal(response.Id, created.RouteValues!["id"]);
        Assert.Same(response, created.Value);
    }

    [Fact]
    public async Task Delete_ReturnsNoContentWhenDeleted()
    {
        var service = Substitute.For<IWorkOrderService>();
        var id = Guid.NewGuid();
        service.DeleteAsync(id, Arg.Any<CancellationToken>()).Returns(true);

        var result = await new WorkOrdersController(service).Delete(id, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task AssignTechnician_ReturnsNotFoundWhenEitherResourceIsMissing()
    {
        var service = Substitute.For<IWorkOrderService>();
        service.AssignTechnicianAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((WorkOrderResponse?)null);

        var result = await new WorkOrdersController(service).AssignTechnician(
            Guid.NewGuid(), new AssignTechnicianRequest(Guid.NewGuid()), CancellationToken.None);

        Assert.IsType<NotFoundResult>(result.Result);
    }
}
````

## OrderManagement.TestSuite/OrderManagement.Tests/Application/TechnicianQueriesTests.cs

````csharp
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
````

## OrderManagement.TestSuite/OrderManagement.Tests/Application/TechnicianServiceTests.cs

````csharp
using FluentValidation;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.Services;
using OrderManagement.Application.Validators;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Exceptions;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.Tests.TestSupport;

namespace OrderManagement.Tests.Application;

public sealed class TechnicianServiceTests
{
    [Fact]
    public async Task CreateAsync_PersistsTechnicianWithNormalizedEmail()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);

        var created = await service.CreateAsync(new CreateTechnicianRequest("Sam Lee", " SAM@Example.COM ", "HVAC"));
        var persisted = await database.Context.Technicians.FindAsync(created.Id);

        Assert.Equal("sam@example.com", created.Email);
        Assert.NotNull(persisted);
        Assert.Equal(TechnicianStatus.Available, persisted.Status);
        Assert.Equal("HVAC", persisted.Specialty);
    }

    [Fact]
    public async Task CreateAsync_RejectsDuplicateEmailRegardlessOfCase()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);
        await service.CreateAsync(new CreateTechnicianRequest("Sam Lee", "sam@example.com", null));

        var exception = await Assert.ThrowsAsync<DomainException>(() =>
            service.CreateAsync(new CreateTechnicianRequest("Alex Doe", " SAM@EXAMPLE.COM ", null)));

        Assert.Contains("already exists", exception.Message);
    }

    [Fact]
    public async Task CreateAsync_RejectsInvalidRequestThroughValidator()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.CreateAsync(new CreateTechnicianRequest("", "invalid", null)));
    }

    [Fact]
    public async Task UpdateAsync_UpdatesDetailsAndRejectsAnotherTechniciansEmail()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);
        var first = await service.CreateAsync(new CreateTechnicianRequest("Sam Lee", "sam@example.com", null));
        var second = await service.CreateAsync(new CreateTechnicianRequest("Alex Doe", "alex@example.com", null));

        var updated = await service.UpdateAsync(first.Id,
            new UpdateTechnicianRequest("Samuel Lee", "SAM@EXAMPLE.COM", "Electrical", TechnicianStatus.Available));

        Assert.NotNull(updated);
        Assert.Equal("Samuel Lee", updated.FullName);
        Assert.Equal("sam@example.com", updated.Email);
        Assert.Equal("Electrical", updated.Specialty);
        Assert.NotNull(updated.UpdatedAt);

        await Assert.ThrowsAsync<DomainException>(() => service.UpdateAsync(first.Id,
            new UpdateTechnicianRequest("Sam Lee", second.Email, null, TechnicianStatus.Available)));
    }

    [Fact]
    public async Task UpdateStatusAsync_ReturnsNullForMissingTechnicianAndPersistsStatus()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);
        var created = await service.CreateAsync(new CreateTechnicianRequest("Sam Lee", "sam@example.com", null));

        Assert.Null(await service.UpdateStatusAsync(Guid.NewGuid(), TechnicianStatus.Busy));
        var updated = await service.UpdateStatusAsync(created.Id, TechnicianStatus.Inactive);

        Assert.NotNull(updated);
        Assert.Equal(TechnicianStatus.Inactive, updated.Status);
        Assert.Equal(TechnicianStatus.Inactive, (await database.Context.Technicians.FindAsync(created.Id))!.Status);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalseForMissingAndDeletesExistingTechnician()
    {
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database.Context);
        var created = await service.CreateAsync(new CreateTechnicianRequest("Sam Lee", "sam@example.com", null));

        Assert.False(await service.DeleteAsync(Guid.NewGuid()));
        Assert.True(await service.DeleteAsync(created.Id));
        Assert.Null(await database.Context.Technicians.FindAsync(created.Id));
    }

    private static TechnicianService CreateService(AppDbContext context) => new(
        new TechnicianRepository(context),
        new UnitOfWork(context),
        new CreateTechnicianRequestValidator(),
        new UpdateTechnicianRequestValidator());
}
````

## OrderManagement.TestSuite/OrderManagement.Tests/Application/WorkOrderQueriesTests.cs

````csharp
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
````

## OrderManagement.TestSuite/OrderManagement.Tests/Application/WorkOrderServiceTests.cs

````csharp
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
````

## OrderManagement.TestSuite/OrderManagement.Tests/Domain/EmailAddressTests.cs

````csharp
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
````

## OrderManagement.TestSuite/OrderManagement.Tests/Domain/TechnicianTests.cs

````csharp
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
````

## OrderManagement.TestSuite/OrderManagement.Tests/Domain/TechnicianUpdateTests.cs

````csharp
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
````

## OrderManagement.TestSuite/OrderManagement.Tests/Domain/WorkOrderTests.cs

````csharp
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.Tests.Domain;

public sealed class WorkOrderTests
{
    [Fact]
    public void Create_TrimsFieldsAndStartsOpen()
    {
        var workOrder = WorkOrder.Create("  Repair door  ", "  Sticking  ", WorkOrderPriority.High);

        Assert.NotEqual(Guid.Empty, workOrder.Id);
        Assert.Equal("Repair door", workOrder.Title);
        Assert.Equal("Sticking", workOrder.Description);
        Assert.Equal(WorkOrderStatus.Open, workOrder.Status);
        Assert.Equal(WorkOrderPriority.High, workOrder.Priority);
        Assert.Null(workOrder.TechnicianId);
    }

    [Theory]
    [InlineData("", WorkOrderPriority.Low)]
    [InlineData("Repair door", (WorkOrderPriority)999)]
    public void Create_RejectsInvalidData(string title, WorkOrderPriority priority)
    {
        Assert.Throws<DomainException>(() => WorkOrder.Create(title, null, priority));
    }

    [Fact]
    public void AssignTechnician_SetsAssignmentAndMovesOpenOrderInProgress()
    {
        var workOrder = WorkOrder.Create("Repair door", null, WorkOrderPriority.Medium);
        var technicianId = Guid.NewGuid();

        workOrder.AssignTechnician(technicianId, " Sam Lee ");

        Assert.Equal(technicianId, workOrder.TechnicianId);
        Assert.Equal("Sam Lee", workOrder.AssignedTo);
        Assert.Equal(WorkOrderStatus.InProgress, workOrder.Status);
    }

    [Fact]
    public void AssignTechnician_RejectsEmptyIdentityAndTerminalOrders()
    {
        var workOrder = WorkOrder.Create("Repair door", null, WorkOrderPriority.Low);
        Assert.Throws<DomainException>(() => workOrder.AssignTechnician(Guid.Empty, "Sam Lee"));
        Assert.Throws<DomainException>(() => workOrder.AssignTechnician(Guid.NewGuid(), " "));

        workOrder.AssignTechnician(Guid.NewGuid(), "Sam Lee");
        workOrder.ChangeStatus(WorkOrderStatus.Completed);

        Assert.Throws<DomainException>(() => workOrder.AssignTechnician(Guid.NewGuid(), "Alex Doe"));
    }

    [Fact]
    public void ChangeStatus_RequiresAssignmentBeforeInProgress()
    {
        var workOrder = WorkOrder.Create("Repair door", null, WorkOrderPriority.Low);

        Assert.Throws<DomainException>(() => workOrder.ChangeStatus(WorkOrderStatus.InProgress));
    }

    [Fact]
    public void UnassignTechnician_ClearsAssignmentAndReopensOrder()
    {
        var workOrder = WorkOrder.Create("Repair door", null, WorkOrderPriority.Low);
        workOrder.AssignTechnician(Guid.NewGuid(), "Sam Lee");

        workOrder.UnassignTechnician();

        Assert.Null(workOrder.TechnicianId);
        Assert.Null(workOrder.AssignedTo);
        Assert.Equal(WorkOrderStatus.Open, workOrder.Status);
    }

    [Fact]
    public void UnassignTechnician_RejectsTerminalOrders()
    {
        var workOrder = WorkOrder.Create("Repair door", null, WorkOrderPriority.Low);
        workOrder.AssignTechnician(Guid.NewGuid(), "Sam Lee");
        workOrder.ChangeStatus(WorkOrderStatus.Cancelled);

        Assert.Throws<DomainException>(() => workOrder.UnassignTechnician());
    }

    [Fact]
    public void TerminalOrder_CannotTransitionToDifferentStatus()
    {
        var workOrder = WorkOrder.Create("Repair door", null, WorkOrderPriority.Low);
        workOrder.ChangeStatus(WorkOrderStatus.Cancelled);

        Assert.Throws<DomainException>(() => workOrder.ChangeStatus(WorkOrderStatus.Open));
    }
}
````

## OrderManagement.TestSuite/OrderManagement.Tests/Domain/WorkOrderUpdateTests.cs

````csharp
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.Tests.Domain;

public sealed class WorkOrderUpdateTests
{
    [Fact]
    public void Update_ChangesDetailsWhenTransitionIsValid()
    {
        var workOrder = WorkOrder.Create("Old title", "Old description", WorkOrderPriority.Low);

        workOrder.Update(" New title ", " New description ", WorkOrderStatus.Open, WorkOrderPriority.High);

        Assert.Equal("New title", workOrder.Title);
        Assert.Equal("New description", workOrder.Description);
        Assert.Equal(WorkOrderPriority.High, workOrder.Priority);
        Assert.Equal(WorkOrderStatus.Open, workOrder.Status);
        Assert.NotNull(workOrder.UpdatedAt);
    }

    [Fact]
    public void Update_DoesNotPartiallyMutateWhenStatusTransitionIsInvalid()
    {
        var workOrder = WorkOrder.Create("Original", "Original description", WorkOrderPriority.Low);

        Assert.Throws<DomainException>(() => workOrder.Update(
            "Changed", "Changed description", WorkOrderStatus.InProgress, WorkOrderPriority.Critical));

        Assert.Equal("Original", workOrder.Title);
        Assert.Equal("Original description", workOrder.Description);
        Assert.Equal(WorkOrderPriority.Low, workOrder.Priority);
        Assert.Equal(WorkOrderStatus.Open, workOrder.Status);
        Assert.Null(workOrder.UpdatedAt);
    }
}
````

## OrderManagement.TestSuite/OrderManagement.Tests/Infrastructure/DatabaseInitializationTests.cs

````csharp
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.Tests.Infrastructure;

public sealed class DatabaseInitializationTests : IDisposable
{
    private readonly string _stateDirectory = Path.Combine(Path.GetTempPath(), "OrderManagementTests", Guid.NewGuid().ToString("N"));
    private const string ConnectionString = "Server=localhost;Database=TestDb;Integrated Security=True";

    [Fact]
    public async Task InitializeOnceAsync_OnlyInitializesOnceForSameDatabase()
    {
        var calls = 0;
        Task Initialize(CancellationToken _) { calls++; return Task.CompletedTask; }

        await DatabaseInitialization.InitializeOnceAsync(ConnectionString, _stateDirectory, Initialize);
        await DatabaseInitialization.InitializeOnceAsync("Server=LOCALHOST;Database=testdb;User Id=user;Password=secret", _stateDirectory, Initialize);

        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task InitializeOnceAsync_RetriesAfterFailure()
    {
        var calls = 0;
        Task Initialize(CancellationToken _)
        {
            calls++;
            return calls == 1 ? Task.FromException(new InvalidOperationException("Initialization failed")) : Task.CompletedTask;
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => DatabaseInitialization.InitializeOnceAsync(ConnectionString, _stateDirectory, Initialize));
        await DatabaseInitialization.InitializeOnceAsync(ConnectionString, _stateDirectory, Initialize);
        await DatabaseInitialization.InitializeOnceAsync(ConnectionString, _stateDirectory, Initialize);

        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task InitializeOnceAsync_InitializesEachDatabaseSeparately()
    {
        var calls = 0;
        Task Initialize(CancellationToken _) { calls++; return Task.CompletedTask; }

        await DatabaseInitialization.InitializeOnceAsync(ConnectionString, _stateDirectory, Initialize);
        await DatabaseInitialization.InitializeOnceAsync("Server=localhost;Database=OtherDb;Integrated Security=True", _stateDirectory, Initialize);

        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task InitializeOnceAsync_RequiresServerAndDatabase()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => DatabaseInitialization.InitializeOnceAsync(
            "Server=localhost;Integrated Security=True", _stateDirectory, _ => Task.CompletedTask));
    }

    [Fact]
    public async Task InitializeOnceAsync_RejectsInvalidState()
    {
        await DatabaseInitialization.InitializeOnceAsync(ConnectionString, _stateDirectory, _ => Task.CompletedTask);
        var marker = Assert.Single(Directory.GetFiles(_stateDirectory));
        await File.WriteAllTextAsync(marker, "invalid");

        await Assert.ThrowsAsync<InvalidOperationException>(() => DatabaseInitialization.InitializeOnceAsync(
            ConnectionString, _stateDirectory, _ => Task.CompletedTask));
    }

    [Fact]
    public async Task InitializeOnceAsync_RejectsConcurrentInitialization()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = DatabaseInitialization.InitializeOnceAsync(ConnectionString, _stateDirectory, async _ =>
        {
            entered.SetResult();
            await release.Task;
        });

        await entered.Task;
        try
        {
            await Assert.ThrowsAsync<IOException>(() => DatabaseInitialization.InitializeOnceAsync(
                ConnectionString, _stateDirectory, _ => Task.CompletedTask));
        }
        finally
        {
            release.SetResult();
            await first;
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(_stateDirectory))
            Directory.Delete(_stateDirectory, recursive: true);
    }
}
````

## OrderManagement.TestSuite/OrderManagement.Tests/Infrastructure/RepositoryTests.cs

````csharp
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
````

## OrderManagement.TestSuite/OrderManagement.Tests/TestSupport/TestDatabase.cs

````csharp
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.Tests.TestSupport;

internal sealed class TestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    private TestDatabase(SqliteConnection connection)
    {
        _connection = connection;
        Context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options);
    }

    public AppDbContext Context { get; }

    public static async Task<TestDatabase> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var database = new TestDatabase(connection);
        await database.Context.Database.EnsureCreatedAsync();
        return database;
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
````

## OrderManagement/OrderManagement.Api/Controllers/TechniciansController.cs

````csharp
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;

namespace OrderManagement.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TechniciansController(ITechnicianService technicianService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<TechnicianResponse>>> GetAll(CancellationToken ct)
            => Ok(await technicianService.GetAllAsync(ct));

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<TechnicianResponse>> GetById(Guid id, CancellationToken ct)
        {
            var item = await technicianService.GetByIdAsync(id, ct);
            return item is null ? NotFound() : Ok(item);
        }

        [HttpGet("paged")]
        public async Task<ActionResult<PagedResult<TechnicianResponse>>> GetPaged(
            [FromQuery] TechnicianQueryParameters query,
            CancellationToken ct)
            => Ok(await technicianService.GetPagedAsync(query, ct));

        [HttpPost]
        public async Task<ActionResult<TechnicianResponse>> Create(
            [FromBody] CreateTechnicianRequest request,
            CancellationToken ct)
        {
            var created = await technicianService.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:guid}")]
        public async Task<ActionResult<TechnicianResponse>> Update(
            Guid id,
            [FromBody] UpdateTechnicianRequest request,
            CancellationToken ct)
        {
            var updated = await technicianService.UpdateAsync(id, request, ct);
            return updated is null ? NotFound() : Ok(updated);
        }

        [HttpPatch("{id:guid}/status")]
        public async Task<ActionResult<TechnicianResponse>> UpdateStatus(
            Guid id,
            [FromBody] UpdateTechnicianStatusRequest request,
            CancellationToken ct)
        {
            var updated = await technicianService.UpdateStatusAsync(id, request.Status, ct);
            return updated is null ? NotFound() : Ok(updated);
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
            => await technicianService.DeleteAsync(id, ct) ? NoContent() : NotFound();
    }
}
````

## OrderManagement/OrderManagement.Api/Controllers/WorkOrdersController.cs

````csharp
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;

namespace OrderManagement.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class WorkOrdersController(IWorkOrderService workOrderService) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<WorkOrderResponse>>> GetAll(CancellationToken ct)
        => Ok(await workOrderService.GetAllAsync(ct));

        [HttpGet("paged")]
        public async Task<ActionResult<PagedResult<WorkOrderResponse>>> GetPaged(
            [FromQuery] WorkOrderQueryParameters query,
            CancellationToken ct)
            => Ok(await workOrderService.GetPagedAsync(query, ct));

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<WorkOrderResponse>> GetById(Guid id, CancellationToken ct)
        {
            var item = await workOrderService.GetByIdAsync(id, ct);
            return item is null ? NotFound() : Ok(item);
        }

        [HttpPost]
        public async Task<ActionResult<WorkOrderResponse>> Create(
            [FromBody] CreateWorkOrderRequest request,
            CancellationToken ct)
        {
            var created = await workOrderService.CreateAsync(request, ct);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:guid}")]
        public async Task<ActionResult<WorkOrderResponse>> Update(
            Guid id,
            [FromBody] UpdateWorkOrderRequest request,
            CancellationToken ct)
        {
            var updated = await workOrderService.UpdateAsync(id, request, ct);
            return updated is null ? NotFound() : Ok(updated);
        }

        [HttpPost("{id:guid}/assign")]
        public async Task<ActionResult<WorkOrderResponse>> AssignTechnician(
            Guid id,
            [FromBody] AssignTechnicianRequest request,
            CancellationToken ct)
        {
            var updated = await workOrderService.AssignTechnicianAsync(id, request.TechnicianId, ct);
            return updated is null ? NotFound() : Ok(updated);
        }

        [HttpPost("{id:guid}/unassign")]
        public async Task<ActionResult<WorkOrderResponse>> UnassignTechnician(Guid id, CancellationToken ct)
        {
            var updated = await workOrderService.UnassignTechnicianAsync(id, ct);
            return updated is null ? NotFound() : Ok(updated);
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
            => await workOrderService.DeleteAsync(id, ct) ? NoContent() : NotFound();
    }
}
````

## OrderManagement/OrderManagement.Api/Middleware/GlobalExceptionHandler.cs

````csharp
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.Api.Middleware
{

    public sealed class GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            var (statusCode, title, detail) = exception switch
            {
                DomainException domainEx => (
                    StatusCodes.Status400BadRequest,
                    "Domain Rule Violation",
                    domainEx.Message),

                ArgumentException argEx => (
                    StatusCodes.Status400BadRequest,
                    "Invalid Argument",
                    argEx.Message),

                ValidationException validationEx => (
                    StatusCodes.Status400BadRequest,
                    "Validation Failed",
                    validationEx.Message),

                _ => (
                    StatusCodes.Status500InternalServerError,
                    "An unexpected error occurred",
                    "Please contact support if the problem persists.")
            };

            if (statusCode >= 500)
                logger.LogError(exception, "Unhandled exception while processing {Method} {Path}",
                    httpContext.Request.Method, httpContext.Request.Path);
            else
                logger.LogWarning(exception, "Handled client/domain error ({StatusCode}) on {Method} {Path}",
                    statusCode, httpContext.Request.Method, httpContext.Request.Path);

            httpContext.Response.StatusCode = statusCode;

            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = new ProblemDetails
                {
                    Status = statusCode,
                    Title = title,
                    Detail = detail,
                    Instance = httpContext.Request.Path,
                    Extensions = exception is ValidationException validationException
                        ? new Dictionary<string, object?>
                        {
                            ["errors"] = validationException.Errors
                                .GroupBy(error => error.PropertyName)
                                .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray())
                        }
                        : new Dictionary<string, object?>()
                }
            });
        }
    }
}
````

## OrderManagement/OrderManagement.Api/Program.cs

````csharp
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using OrderManagement.Api.Middleware;
using OrderManagement.Application;
using OrderManagement.Infrastructure;
using OrderManagement.Infrastructure.Persistence;

var testConnection = args.Contains("--test-connection", StringComparer.OrdinalIgnoreCase);
var applicationArgs = args.Where(arg => !string.Equals(arg, "--test-connection", StringComparison.OrdinalIgnoreCase)).ToArray();
var builder = WebApplication.CreateBuilder(applicationArgs);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (testConnection)
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.OpenConnectionAsync();
        await dbContext.Database.CloseConnectionAsync();
        app.Logger.LogInformation("Database connection succeeded.");
    }

    await app.DisposeAsync();
    return;
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");
await DatabaseInitialization.InitializeOnceAsync(
    connectionString,
    Path.Combine(app.Environment.ContentRootPath, ".database-initialization"),
    async ct =>
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync(ct);
        await DatabaseSeeder.SeedAsync(dbContext, ct);
    });

app.Run();
````

## OrderManagement/OrderManagement.Application/Abstractions/IRepository.cs

````csharp
using OrderManagement.Domain.Common;

namespace OrderManagement.Application.Abstractions
{
    public interface IRepository<T> where T : Entity
    {
        Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<T?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default);
        void Add(T entity);
        void Update(T entity);
        void Remove(T entity);
    }
}
````

## OrderManagement/OrderManagement.Application/Abstractions/ITechnicianRepository.cs

````csharp
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Abstractions
{
    public interface ITechnicianRepository : IRepository<Technician>
    {
        Task<Technician?> GetByEmailAsync(string email, CancellationToken ct = default);
        Task<IReadOnlyList<Technician>> GetAllAsync(CancellationToken ct = default);

        Task<PagedResult<Technician>> GetPagedAsync(TechnicianQueryParameters query, CancellationToken ct = default);
    }
}
````

## OrderManagement/OrderManagement.Application/Abstractions/ITechnicianService.cs

````csharp
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Abstractions
{
    public interface ITechnicianService
    {
        Task<IReadOnlyList<TechnicianResponse>> GetAllAsync(CancellationToken ct = default);
        Task<TechnicianResponse?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<PagedResult<TechnicianResponse>> GetPagedAsync(TechnicianQueryParameters query, CancellationToken ct = default);
        Task<TechnicianResponse> CreateAsync(CreateTechnicianRequest request, CancellationToken ct = default);
        Task<TechnicianResponse?> UpdateAsync(Guid id, UpdateTechnicianRequest request, CancellationToken ct = default);
        Task<TechnicianResponse?> UpdateStatusAsync(Guid id, TechnicianStatus status, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
````

## OrderManagement/OrderManagement.Application/Abstractions/IUnitOfWork.cs

````csharp
namespace OrderManagement.Application.Abstractions
{
    public interface IUnitOfWork
    {
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
````

## OrderManagement/OrderManagement.Application/Abstractions/IWorkOrderRepository.cs

````csharp
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Abstractions
{
    public interface IWorkOrderRepository : IRepository<WorkOrder>
    {
        Task<IReadOnlyList<WorkOrder>> GetAllAsync(CancellationToken ct = default);

        Task<PagedResult<WorkOrder>> GetPagedAsync(WorkOrderQueryParameters query, CancellationToken ct = default);

        Task<bool> HasOtherInProgressAssignmentsAsync(Guid technicianId, Guid excludingWorkOrderId, CancellationToken ct = default);
    }
}
````

## OrderManagement/OrderManagement.Application/Abstractions/IWorkOrderService.cs

````csharp
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;

namespace OrderManagement.Application.Abstractions
{
    public interface IWorkOrderService
    {
        Task<IReadOnlyList<WorkOrderResponse>> GetAllAsync(CancellationToken ct = default);
        Task<PagedResult<WorkOrderResponse>> GetPagedAsync(WorkOrderQueryParameters query, CancellationToken ct = default);
        Task<WorkOrderResponse?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<WorkOrderResponse?> AssignTechnicianAsync(Guid workOrderId, Guid technicianId, CancellationToken ct = default);
        Task<WorkOrderResponse?> UnassignTechnicianAsync(Guid workOrderId, CancellationToken ct = default);
        Task<WorkOrderResponse> CreateAsync(CreateWorkOrderRequest request, CancellationToken ct = default);
        Task<WorkOrderResponse?> UpdateAsync(Guid id, UpdateWorkOrderRequest request, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
````

## OrderManagement/OrderManagement.Application/DTOs/PaginationDtos.cs

````csharp
namespace OrderManagement.Application.DTOs
{
    public sealed record PagedResult<T>(
        IReadOnlyList<T> Items,
        int PageNumber,
        int PageSize,
        int TotalCount)
    {
        public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < TotalPages;
    }
}
````

## OrderManagement/OrderManagement.Application/DTOs/TechnicianDtos.cs

````csharp
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.DTOs
{
    public sealed record CreateTechnicianRequest(
        string FullName,
        string Email,
        string? Specialty
    );

    public sealed record UpdateTechnicianRequest(
        string FullName,
        string Email,
        string? Specialty,
        TechnicianStatus Status
    );

    public sealed record UpdateTechnicianStatusRequest(TechnicianStatus Status);

    public sealed record TechnicianResponse(
        Guid Id,
        string FullName,
        string Email,
        string? Specialty,
        TechnicianStatus Status,
        DateTime CreatedAt,
        DateTime? UpdatedAt
    );
}
````

## OrderManagement/OrderManagement.Application/DTOs/WorkOrderDtos.cs

````csharp
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.DTOs
{
    public sealed record CreateWorkOrderRequest(
        string Title,
        string? Description,
        WorkOrderPriority Priority,
        Guid? TechnicianId
    );

    public sealed record UpdateWorkOrderRequest(
        string Title,
        string? Description,
        WorkOrderStatus Status,
        WorkOrderPriority Priority
    );

    public sealed record AssignTechnicianRequest(Guid TechnicianId);

    public sealed record WorkOrderResponse(
        Guid Id,
        string Title,
        string? Description,
        WorkOrderStatus Status,
        WorkOrderPriority Priority,
        string? AssignedTo,
        Guid? TechnicianId,
        DateTime CreatedAt,
        DateTime? UpdatedAt
    );
}
````

## OrderManagement/OrderManagement.Application/DependencyInjection.cs

````csharp
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.Services;
using OrderManagement.Application.Validators;

namespace OrderManagement.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IWorkOrderService, WorkOrderService>();
        services.AddScoped<ITechnicianService, TechnicianService>();

        services.AddScoped<IValidator<CreateWorkOrderRequest>, CreateWorkOrderRequestValidator>();
        services.AddScoped<IValidator<UpdateWorkOrderRequest>, UpdateWorkOrderRequestValidator>();
        services.AddScoped<IValidator<CreateTechnicianRequest>, CreateTechnicianRequestValidator>();
        services.AddScoped<IValidator<UpdateTechnicianRequest>, UpdateTechnicianRequestValidator>();

        return services;
    }
}
````

## OrderManagement/OrderManagement.Application/QueryParameters/TechnicianQueryParameters.cs

````csharp
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.QueryParameters
{
    public sealed record TechnicianQueryParameters(
   TechnicianStatus? Status = null,
   string? Search = null,
   int PageNumber = 1,
   int PageSize = 10);
}
````

## OrderManagement/OrderManagement.Application/QueryParameters/WorkOrderQueryParameters.cs

````csharp
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.QueryParameters
{
    public sealed record WorkOrderQueryParameters(
    WorkOrderStatus? Status = null,
    WorkOrderPriority? Priority = null,
    string? Search = null,
    int PageNumber = 1,
    int PageSize = 10);
}
````

## OrderManagement/OrderManagement.Application/Services/TechnicianService.cs

````csharp
using FluentValidation;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.Application.Services
{
    public class TechnicianService(ITechnicianRepository technicianRepository, IUnitOfWork unitOfWork, IValidator<CreateTechnicianRequest> createValidator, IValidator<UpdateTechnicianRequest> updateValidator) : ITechnicianService
    {
        public async Task<IReadOnlyList<TechnicianResponse>> GetAllAsync(CancellationToken ct = default)
        {
            var items = await technicianRepository.GetAllAsync(ct);
            return items.Select(ToResponse).ToList();
        }

        public async Task<TechnicianResponse?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var entity = await technicianRepository.GetByIdAsync(id, ct);
            return entity is null ? null : ToResponse(entity);
        }

        public async Task<PagedResult<TechnicianResponse>> GetPagedAsync(
            TechnicianQueryParameters query,
            CancellationToken ct = default)
        {
            var paged = await technicianRepository.GetPagedAsync(query, ct);
            var mapped = paged.Items.Select(ToResponse).ToList();
            return new PagedResult<TechnicianResponse>(mapped, paged.PageNumber, paged.PageSize, paged.TotalCount);
        }

        public async Task<TechnicianResponse> CreateAsync(
            CreateTechnicianRequest request,
            CancellationToken ct = default)
        {
            await createValidator.ValidateAndThrowAsync(request, ct);

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            if (await technicianRepository.GetByEmailAsync(normalizedEmail, ct) is not null)
                throw new DomainException("A technician with this email already exists.");

            var entity = Technician.Create(request.FullName, normalizedEmail, request.Specialty);

            technicianRepository.Add(entity);
            await unitOfWork.SaveChangesAsync(ct);

            return ToResponse(entity);
        }

        public async Task<TechnicianResponse?> UpdateAsync(
            Guid id,
            UpdateTechnicianRequest request,
            CancellationToken ct = default)
        {
            await updateValidator.ValidateAndThrowAsync(request, ct);

            var entity = await technicianRepository.GetTrackedByIdAsync(id, ct);
            if (entity is null)
                return null;

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var existing = await technicianRepository.GetByEmailAsync(normalizedEmail, ct);
            if (existing is not null && existing.Id != entity.Id)
                throw new DomainException("A technician with this email already exists.");

            entity.Update(request.FullName, normalizedEmail, request.Specialty, request.Status);

            technicianRepository.Update(entity);
            await unitOfWork.SaveChangesAsync(ct);
            return ToResponse(entity);
        }

        public async Task<TechnicianResponse?> UpdateStatusAsync(
            Guid id,
            TechnicianStatus status,
            CancellationToken ct = default)
        {
            var entity = await technicianRepository.GetTrackedByIdAsync(id, ct);
            if (entity is null)
                return null;

            entity.ChangeStatus(status);

            technicianRepository.Update(entity);
            await unitOfWork.SaveChangesAsync(ct);
            return ToResponse(entity);
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            var entity = await technicianRepository.GetTrackedByIdAsync(id, ct);
            if (entity is null)
                return false;

            technicianRepository.Remove(entity);
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }

        private static TechnicianResponse ToResponse(Technician x) => new(
            x.Id,
            x.FullName,
            x.Email.Value,
            x.Specialty,
            x.Status,
            x.CreatedAt,
            x.UpdatedAt);
    }
}
````

## OrderManagement/OrderManagement.Application/Services/WorkOrderService.cs

````csharp
using FluentValidation;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.Application.Services
{
    public class WorkOrderService(IWorkOrderRepository workOrderRepository, ITechnicianRepository technicianRepository, IUnitOfWork unitOfWork, IValidator<CreateWorkOrderRequest> createValidator, IValidator<UpdateWorkOrderRequest> updateValidator) : IWorkOrderService
    {
        public async Task<IReadOnlyList<WorkOrderResponse>> GetAllAsync(CancellationToken ct = default)
        {
            var items = await workOrderRepository.GetAllAsync(ct);
            return items.Select(ToResponse).ToList();
        }

        public async Task<WorkOrderResponse?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var entity = await workOrderRepository.GetByIdAsync(id, ct);
            return entity is null ? null : ToResponse(entity);
        }

        public async Task<PagedResult<WorkOrderResponse>> GetPagedAsync(
        WorkOrderQueryParameters query,
        CancellationToken ct = default)
        {
            var paged = await workOrderRepository.GetPagedAsync(query, ct);
            var mapped = paged.Items.Select(ToResponse).ToList();
            return new PagedResult<WorkOrderResponse>(mapped, paged.PageNumber, paged.PageSize, paged.TotalCount);
        }

        public async Task<WorkOrderResponse?> AssignTechnicianAsync(
            Guid workOrderId,
            Guid technicianId,
            CancellationToken ct = default)
        {
            var workOrder = await workOrderRepository.GetTrackedByIdAsync(workOrderId, ct);
            var technician = await technicianRepository.GetTrackedByIdAsync(technicianId, ct);
            if (workOrder is null || technician is null)
                return null;

            if (technician.Status == TechnicianStatus.Inactive)
                throw new OrderManagement.Domain.Exceptions.DomainException("Inactive technicians cannot be assigned work orders.");

            var previousTechnicianId = workOrder.TechnicianId;
            workOrder.AssignTechnician(technician.Id, technician.FullName);
            technician.MarkBusy();
            if (previousTechnicianId != technician.Id)
                await MarkTechnicianAvailableIfUnassignedAsync(previousTechnicianId, workOrder.Id, ct);

            await unitOfWork.SaveChangesAsync(ct);
            return ToResponse(workOrder);
        }

        public async Task<WorkOrderResponse?> UnassignTechnicianAsync(
            Guid workOrderId,
            CancellationToken ct = default)
        {
            var workOrder = await workOrderRepository.GetTrackedByIdAsync(workOrderId, ct);
            if (workOrder is null)
                return null;

            var technicianId = workOrder.TechnicianId;
            workOrder.UnassignTechnician();
            await MarkTechnicianAvailableIfUnassignedAsync(technicianId, workOrder.Id, ct);
            await unitOfWork.SaveChangesAsync(ct);
            return ToResponse(workOrder);
        }

        public async Task<WorkOrderResponse> CreateAsync(
            CreateWorkOrderRequest request,
            CancellationToken ct = default)
        {
            await createValidator.ValidateAndThrowAsync(request, ct);

            Technician? technician = null;
            if (request.TechnicianId is Guid technicianId)
            {
                technician = await technicianRepository.GetTrackedByIdAsync(technicianId, ct);
                if (technician is null)
                    throw new DomainException("The selected technician does not exist.");

                if (technician.Status == TechnicianStatus.Inactive)
                    throw new DomainException("Inactive technicians cannot be assigned work orders.");
            }

            var entity = WorkOrder.Create(request.Title, request.Description, request.Priority);
            if (technician is not null)
            {
                entity.AssignTechnician(technician.Id, technician.FullName);
                technician.MarkBusy();
            }

            workOrderRepository.Add(entity);
            await unitOfWork.SaveChangesAsync(ct);

            return ToResponse(entity);
        }

        public async Task<WorkOrderResponse?> UpdateAsync(
            Guid id,
            UpdateWorkOrderRequest request,
            CancellationToken ct = default)
        {
            await updateValidator.ValidateAndThrowAsync(request, ct);

            var entity = await workOrderRepository.GetTrackedByIdAsync(id, ct);
            if (entity is null)
                return null;

            var technicianId = entity.TechnicianId;
            entity.Update(
                request.Title,
                request.Description,
                request.Status,
                request.Priority);

            if (request.Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled)
                await MarkTechnicianAvailableIfUnassignedAsync(technicianId, entity.Id, ct);

            workOrderRepository.Update(entity);
            await unitOfWork.SaveChangesAsync(ct);
            return ToResponse(entity);
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            var entity = await workOrderRepository.GetTrackedByIdAsync(id, ct);
            if (entity is null)
                return false;

            var technicianId = entity.TechnicianId;
            workOrderRepository.Remove(entity);
            await MarkTechnicianAvailableIfUnassignedAsync(technicianId, entity.Id, ct);
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }

        private async Task MarkTechnicianAvailableIfUnassignedAsync(
            Guid? technicianId,
            Guid excludingWorkOrderId,
            CancellationToken ct)
        {
            if (technicianId is not Guid id)
                return;

            var technician = await technicianRepository.GetTrackedByIdAsync(id, ct);
            if (technician?.Status == TechnicianStatus.Busy &&
                !await workOrderRepository.HasOtherInProgressAssignmentsAsync(id, excludingWorkOrderId, ct))
            {
                technician.MarkAvailable();
            }
        }

        private static WorkOrderResponse ToResponse(WorkOrder x) => new(
            x.Id,
            x.Title,
            x.Description,
            x.Status,
            x.Priority,
            x.AssignedTo,
            x.TechnicianId,
            x.CreatedAt,
            x.UpdatedAt);
    }
}
````

## OrderManagement/OrderManagement.Application/Validators/CreateTechnicianRequestValidator.cs

````csharp
using FluentValidation;
using OrderManagement.Application.DTOs;

namespace OrderManagement.Application.Validators
{
    public class CreateTechnicianRequestValidator : AbstractValidator<CreateTechnicianRequest>
    {
        public CreateTechnicianRequestValidator()
        {
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Full name is required.")
                .MaximumLength(100).WithMessage("Full name cannot exceed 100 characters.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("Email must be a valid email address.")
                .MaximumLength(100).WithMessage("Email cannot exceed 100 characters.");

            RuleFor(x => x.Specialty)
                .MaximumLength(100).WithMessage("Specialty cannot exceed 100 characters.");
        }
    }
}
````

## OrderManagement/OrderManagement.Application/Validators/CreateWorkOrderRequestValidator.cs

````csharp
using FluentValidation;
using OrderManagement.Application.DTOs;

namespace OrderManagement.Application.Validators
{
    public class CreateWorkOrderRequestValidator : AbstractValidator<CreateWorkOrderRequest>
    {
        public CreateWorkOrderRequestValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Title is required.")
                .MaximumLength(200).WithMessage("Title cannot exceed 200 characters.");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Description cannot exceed 1000 characters.");

            RuleFor(x => x.Priority)
                .IsInEnum().WithMessage("Priority must be a valid value.");

            RuleFor(x => x.TechnicianId)
                .Must(id => !id.HasValue || id.Value != Guid.Empty)
                .WithMessage("TechnicianId must be a valid identifier.");
        }
    }
}
````

## OrderManagement/OrderManagement.Application/Validators/UpdateTechnicianRequestValidator.cs

````csharp
using FluentValidation;
using OrderManagement.Application.DTOs;

namespace OrderManagement.Application.Validators
{
    public class UpdateTechnicianRequestValidator : AbstractValidator<UpdateTechnicianRequest>
    {
        public UpdateTechnicianRequestValidator()
        {
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Full name is required.")
                .MaximumLength(100).WithMessage("Full name cannot exceed 100 characters.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("Email must be a valid email address.")
                .MaximumLength(100).WithMessage("Email cannot exceed 100 characters.");

            RuleFor(x => x.Specialty)
                .MaximumLength(100).WithMessage("Specialty cannot exceed 100 characters.");

            RuleFor(x => x.Status)
                .IsInEnum().WithMessage("Status must be a valid value.");
        }
    }
}
````

## OrderManagement/OrderManagement.Application/Validators/UpdateWorkOrderRequestValidator.cs

````csharp
using FluentValidation;
using OrderManagement.Application.DTOs;

namespace OrderManagement.Application.Validators
{
    public class UpdateWorkOrderRequestValidator : AbstractValidator<UpdateWorkOrderRequest>
    {
        public UpdateWorkOrderRequestValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Title is required.")
                .MaximumLength(200).WithMessage("Title cannot exceed 200 characters.");

            RuleFor(x => x.Description)
                .MaximumLength(1000).WithMessage("Description cannot exceed 1000 characters.");

            RuleFor(x => x.Status)
                .IsInEnum().WithMessage("Status must be a valid value.");

            RuleFor(x => x.Priority)
                .IsInEnum().WithMessage("Priority must be a valid value.");
        }
    }
}
````

## OrderManagement/OrderManagement.Domain/Common/AggregateRoot.cs

````csharp
namespace OrderManagement.Domain.Common;

public abstract class AggregateRoot : Entity
{
}
````

## OrderManagement/OrderManagement.Domain/Common/Entity.cs

````csharp
namespace OrderManagement.Domain.Common
{
    public abstract class Entity
    {
        public Guid Id { get; protected set; } = Guid.NewGuid();
    }
}
````

## OrderManagement/OrderManagement.Domain/Entities/Technician.cs

````csharp
using OrderManagement.Domain.Common;
using OrderManagement.Domain.Exceptions;
using OrderManagement.Domain.ValueObjects;

namespace OrderManagement.Domain.Entities
{
    public class Technician : AggregateRoot
    {
        public string FullName { get; private set; } = string.Empty;
        public EmailAddress Email { get; private set; } = null!;
        public string? Specialty { get; private set; }
        public TechnicianStatus Status { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public DateTime? UpdatedAt { get; private set; }

        private Technician() { } // For EF Core materialization

        public static Technician Create(string fullName, string email, string? specialty)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                throw new DomainException("Technician full name is required.");

            if (string.IsNullOrWhiteSpace(email))
                throw new DomainException("Technician email is required.");

            return new Technician
            {
                Id = Guid.NewGuid(),
                FullName = fullName.Trim(),
                Email = EmailAddress.Create(email),
                Specialty = specialty?.Trim(),
                Status = TechnicianStatus.Available,
                CreatedAt = DateTime.UtcNow
            };
        }

        public void UpdateDetails(string fullName, string email, string? specialty)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                throw new DomainException("Technician full name is required.");

            var emailAddress = EmailAddress.Create(email);

            FullName = fullName.Trim();
            Email = emailAddress;
            Specialty = specialty?.Trim();
            UpdatedAt = DateTime.UtcNow;
        }

        public void Update(string fullName, string email, string? specialty, TechnicianStatus status)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                throw new DomainException("Technician full name is required.");

            var emailAddress = EmailAddress.Create(email);
            ValidateStatus(status);

            FullName = fullName.Trim();
            Email = emailAddress;
            Specialty = specialty?.Trim();
            ChangeStatus(status);
        }

        public void ChangeStatus(TechnicianStatus status)
        {
            ValidateStatus(status);
            Status = status;
            UpdatedAt = DateTime.UtcNow;
        }

        private void ValidateStatus(TechnicianStatus status)
        {
            if (!Enum.IsDefined(status))
                throw new DomainException("Technician status is invalid.");

            if (Status == TechnicianStatus.Inactive && status == TechnicianStatus.Busy)
                throw new DomainException("Inactive technicians cannot be marked busy.");
        }

        public void MarkBusy()
        {
            if (Status == TechnicianStatus.Inactive)
                throw new DomainException("Inactive technicians cannot be marked busy.");

            Status = TechnicianStatus.Busy;
            UpdatedAt = DateTime.UtcNow;
        }

        public void MarkAvailable()
        {
            if (Status == TechnicianStatus.Inactive)
                throw new DomainException("Inactive technicians must be reactivated before becoming available.");

            Status = TechnicianStatus.Available;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Deactivate()
        {
            Status = TechnicianStatus.Inactive;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Activate()
        {
            Status = TechnicianStatus.Available;
            UpdatedAt = DateTime.UtcNow;
        }
    }

    public enum TechnicianStatus
    {
        Available = 0,
        Busy = 1,
        Inactive = 2
    }
}
````

## OrderManagement/OrderManagement.Domain/Entities/WorkOrder.cs

````csharp
using OrderManagement.Domain.Common;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.Domain.Entities
{

    public class WorkOrder : AggregateRoot
    {
        public string Title { get; private set; } = string.Empty;

        public string? Description { get; private set; }

        public WorkOrderStatus Status { get; private set; }

        public WorkOrderPriority Priority { get; private set; }

        public string? AssignedTo { get; private set; }

        public DateTime CreatedAt { get; private set; }

        public DateTime? UpdatedAt { get; private set; }

        public Guid? TechnicianId { get; private set; }

        private WorkOrder() { } // For EF Core materialization

        public static WorkOrder Create(string title, string? description, WorkOrderPriority priority)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new DomainException("Work order title is required.");

            if (!Enum.IsDefined(priority))
                throw new DomainException("Work order priority is invalid.");

            return new WorkOrder
            {
                Id = Guid.NewGuid(),
                Title = title.Trim(),
                Description = description?.Trim(),
                Status = WorkOrderStatus.Open,
                Priority = priority,
                CreatedAt = DateTime.UtcNow
            };
        }

        public void Update(string title, string? description, WorkOrderStatus status, WorkOrderPriority priority)
        {
            if (string.IsNullOrWhiteSpace(title))
                throw new DomainException("Work order title is required.");

            if (!Enum.IsDefined(priority))
                throw new DomainException("Work order priority is invalid.");

            ValidateStatusChange(status);

            Title = title.Trim();
            Description = description?.Trim();
            Priority = priority;
            Status = status;
            UpdatedAt = DateTime.UtcNow;
        }

        public void ChangeStatus(WorkOrderStatus status)
        {
            ValidateStatusChange(status);
            Status = status;
            UpdatedAt = DateTime.UtcNow;
        }

        private void ValidateStatusChange(WorkOrderStatus status)
        {
            if (!Enum.IsDefined(status))
                throw new DomainException("Work order status is invalid.");

            if (Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled && status != Status)
                throw new DomainException($"Cannot change a work order that is already {Status.ToString().ToLowerInvariant()}.");

            if (status == WorkOrderStatus.InProgress && TechnicianId is null)
                throw new DomainException("A work order must have an assigned technician before it can be in progress.");

            if (status == WorkOrderStatus.Open && TechnicianId is not null)
                throw new DomainException("Unassign the technician before reopening a work order.");
        }

        public void UnassignTechnician()
        {
            if (Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled)
                throw new DomainException("Cannot unassign a technician from a completed or cancelled work order.");

            TechnicianId = null;
            AssignedTo = null;
            if (Status == WorkOrderStatus.InProgress)
                Status = WorkOrderStatus.Open;

            UpdatedAt = DateTime.UtcNow;
        }

        public void AssignTechnician(Guid technicianId, string technicianName)
        {
            if (technicianId == Guid.Empty)
                throw new DomainException("A valid technician is required.");

            if (string.IsNullOrWhiteSpace(technicianName))
                throw new DomainException("Technician name is required.");

            if (Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled)
                throw new DomainException("Cannot assign a technician to a completed or cancelled work order.");

            TechnicianId = technicianId;
            AssignedTo = technicianName.Trim();
            if (Status == WorkOrderStatus.Open)
                Status = WorkOrderStatus.InProgress;

            UpdatedAt = DateTime.UtcNow;
        }

    }

    public enum WorkOrderStatus
    {
        Open = 0,
        InProgress = 1,
        Completed = 2,
        Cancelled = 3
    }

    public enum WorkOrderPriority
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Critical = 3
    }
}
````

## OrderManagement/OrderManagement.Domain/Exceptions/DomainException.cs

````csharp
// OrderManagement.Domain/Exceptions/DomainException.cs
namespace OrderManagement.Domain.Exceptions;

public sealed class DomainException(string message) : Exception(message);
````

## OrderManagement/OrderManagement.Domain/ValueObjects/EmailAddress.cs

````csharp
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
````

## OrderManagement/OrderManagement.Infrastructure/DependencyInjection.cs

````csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Application.Abstractions;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

            services.AddScoped<IWorkOrderRepository, WorkOrderRepository>();
            services.AddScoped<ITechnicianRepository, TechnicianRepository>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            return services;
        }
    }
}
````

## OrderManagement/OrderManagement.Infrastructure/Migrations/20261119095337_InitialCreate.Designer.cs

````csharp
// <auto-generated />
using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using OrderManagement.Infrastructure.Persistence;

#nullable disable

namespace OrderManagement.Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261119095337_InitialCreate")]
    partial class InitialCreate
    {
        /// <inheritdoc />
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "10.0.15")
                .HasAnnotation("Relational:MaxIdentifierLength", 128);

            SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

            modelBuilder.Entity("OrderManagement.Domain.Entities.WorkOrder", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uniqueidentifier");

                    b.Property<string>("AssignedTo")
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("Description")
                        .HasMaxLength(1000)
                        .HasColumnType("nvarchar(1000)");

                    b.Property<string>("Priority")
                        .IsRequired()
                        .HasMaxLength(32)
                        .HasColumnType("nvarchar(32)");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(32)
                        .HasColumnType("nvarchar(32)");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<DateTime?>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("CreatedAt");

                    b.HasIndex("Status");

                    b.ToTable("WorkOrders");
                });
#pragma warning restore 612, 618
        }
    }
}
````

## OrderManagement/OrderManagement.Infrastructure/Migrations/20261119095337_InitialCreate.cs

````csharp
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkOrders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    AssignedTo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkOrders", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_CreatedAt",
                table: "WorkOrders",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_Status",
                table: "WorkOrders",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkOrders");
        }
    }
}
````

## OrderManagement/OrderManagement.Infrastructure/Migrations/20261202050052_AddTechniciansAndWorkOrderRelationship.Designer.cs

````csharp
// <auto-generated />
using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using OrderManagement.Infrastructure.Persistence;

#nullable disable

namespace OrderManagement.Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261202050052_AddTechniciansAndWorkOrderRelationship")]
    partial class AddTechniciansAndWorkOrderRelationship
    {
        /// <inheritdoc />
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "10.0.15")
                .HasAnnotation("Relational:MaxIdentifierLength", 128);

            SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

            modelBuilder.Entity("OrderManagement.Domain.Entities.Technician", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uniqueidentifier");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("Email")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("FullName")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("Specialty")
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(32)
                        .HasColumnType("nvarchar(32)");

                    b.Property<DateTime?>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("CreatedAt");

                    b.HasIndex("Email")
                        .IsUnique();

                    b.HasIndex("Status");

                    b.ToTable("Technicians", (string)null);
                });

            modelBuilder.Entity("OrderManagement.Domain.Entities.WorkOrder", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uniqueidentifier");

                    b.Property<string>("AssignedTo")
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("Description")
                        .HasMaxLength(1000)
                        .HasColumnType("nvarchar(1000)");

                    b.Property<string>("Priority")
                        .IsRequired()
                        .HasMaxLength(32)
                        .HasColumnType("nvarchar(32)");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(32)
                        .HasColumnType("nvarchar(32)");

                    b.Property<Guid?>("TechnicianId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<DateTime?>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("CreatedAt");

                    b.HasIndex("Status");

                    b.HasIndex("TechnicianId");

                    b.ToTable("WorkOrders", (string)null);
                });

            modelBuilder.Entity("OrderManagement.Domain.Entities.WorkOrder", b =>
                {
                    b.HasOne("OrderManagement.Domain.Entities.Technician", null)
                        .WithMany()
                        .HasForeignKey("TechnicianId")
                        .OnDelete(DeleteBehavior.SetNull);
                });
#pragma warning restore 612, 618
        }
    }
}
````

## OrderManagement/OrderManagement.Infrastructure/Migrations/20261202050052_AddTechniciansAndWorkOrderRelationship.cs

````csharp
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTechniciansAndWorkOrderRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TechnicianId",
                table: "WorkOrders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Technicians",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Specialty = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Technicians", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkOrders_TechnicianId",
                table: "WorkOrders",
                column: "TechnicianId");

            migrationBuilder.CreateIndex(
                name: "IX_Technicians_CreatedAt",
                table: "Technicians",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Technicians_Email",
                table: "Technicians",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Technicians_Status",
                table: "Technicians",
                column: "Status");

            migrationBuilder.AddForeignKey(
                name: "FK_WorkOrders_Technicians_TechnicianId",
                table: "WorkOrders",
                column: "TechnicianId",
                principalTable: "Technicians",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WorkOrders_Technicians_TechnicianId",
                table: "WorkOrders");

            migrationBuilder.DropTable(
                name: "Technicians");

            migrationBuilder.DropIndex(
                name: "IX_WorkOrders_TechnicianId",
                table: "WorkOrders");

            migrationBuilder.DropColumn(
                name: "TechnicianId",
                table: "WorkOrders");
        }
    }
}
````

## OrderManagement/OrderManagement.Infrastructure/Migrations/AppDbContextModelSnapshot.cs

````csharp
// <auto-generated />
using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using OrderManagement.Infrastructure.Persistence;

#nullable disable

namespace OrderManagement.Infrastructure.Migrations
{
    [DbContext(typeof(AppDbContext))]
    partial class AppDbContextModelSnapshot : ModelSnapshot
    {
        protected override void BuildModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "10.0.15")
                .HasAnnotation("Relational:MaxIdentifierLength", 128);

            SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

            modelBuilder.Entity("OrderManagement.Domain.Entities.Technician", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uniqueidentifier");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("Email")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("FullName")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("Specialty")
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(32)
                        .HasColumnType("nvarchar(32)");

                    b.Property<DateTime?>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("CreatedAt");

                    b.HasIndex("Email")
                        .IsUnique();

                    b.HasIndex("Status");

                    b.ToTable("Technicians", (string)null);
                });

            modelBuilder.Entity("OrderManagement.Domain.Entities.WorkOrder", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uniqueidentifier");

                    b.Property<string>("AssignedTo")
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<DateTime>("CreatedAt")
                        .HasColumnType("datetime2");

                    b.Property<string>("Description")
                        .HasMaxLength(1000)
                        .HasColumnType("nvarchar(1000)");

                    b.Property<string>("Priority")
                        .IsRequired()
                        .HasMaxLength(32)
                        .HasColumnType("nvarchar(32)");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(32)
                        .HasColumnType("nvarchar(32)");

                    b.Property<Guid?>("TechnicianId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<DateTime?>("UpdatedAt")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("CreatedAt");

                    b.HasIndex("Status");

                    b.HasIndex("TechnicianId");

                    b.ToTable("WorkOrders", (string)null);
                });

            modelBuilder.Entity("OrderManagement.Domain.Entities.WorkOrder", b =>
                {
                    b.HasOne("OrderManagement.Domain.Entities.Technician", null)
                        .WithMany()
                        .HasForeignKey("TechnicianId")
                        .OnDelete(DeleteBehavior.SetNull);
                });
#pragma warning restore 612, 618
        }
    }
}
````

## OrderManagement/OrderManagement.Infrastructure/Persistence/AppDbContext.cs

````csharp
using Microsoft.EntityFrameworkCore;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Infrastructure.Persistence
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();
        public DbSet<Technician> Technicians => Set<Technician>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<WorkOrder>(entity =>
            {
                entity.ToTable("WorkOrders");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(200).IsRequired();
                entity.Property(e => e.Description).HasMaxLength(1000);
                entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
                entity.Property(e => e.Priority).HasConversion<string>().HasMaxLength(32);
                entity.Property(e => e.AssignedTo).HasMaxLength(100);
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.CreatedAt);
                entity.HasOne<Technician>()
                    .WithMany()
                    .HasForeignKey(x => x.TechnicianId)
                    .OnDelete(DeleteBehavior.SetNull);
                entity.HasIndex(x => x.TechnicianId);
            });

            modelBuilder.Entity<Technician>(entity =>
            {
                entity.ToTable("Technicians");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.FullName).IsRequired().HasMaxLength(100);
                entity.OwnsOne(e => e.Email, email =>
                {
                    email.Property(value => value.Value)
                        .HasColumnName("Email")
                        .IsRequired()
                        .HasMaxLength(100);
                    email.HasIndex(value => value.Value).IsUnique();
                });
                entity.Navigation(e => e.Email).IsRequired();
                entity.Property(e => e.Specialty).HasMaxLength(100);
                entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
                entity.HasIndex(e => e.Status);
                entity.HasIndex(e => e.CreatedAt);
            });
        }
    }
}
````

## OrderManagement/OrderManagement.Infrastructure/Persistence/DatabaseInitialization.cs

````csharp
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace OrderManagement.Infrastructure.Persistence;

public static class DatabaseInitialization
{
    public static async Task InitializeOnceAsync(
        string connectionString,
        string stateDirectory,
        Func<CancellationToken, Task> initialize,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(stateDirectory);
        ArgumentNullException.ThrowIfNull(initialize);

        var connection = new SqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(connection.DataSource) || string.IsNullOrWhiteSpace(connection.InitialCatalog))
            throw new InvalidOperationException("The connection string must specify a SQL Server and database for initialization.");

        var identity = $"{connection.DataSource.Trim().ToUpperInvariant()}\n{connection.InitialCatalog.Trim().ToUpperInvariant()}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        Directory.CreateDirectory(stateDirectory);
        var markerPath = Path.Combine(stateDirectory, $"{hash}.state");

        await using var marker = new FileStream(markerPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        if (marker.Length == 1 && marker.ReadByte() == 1)
            return;
        if (marker.Length != 0)
            throw new InvalidOperationException($"Database initialization state is invalid: {markerPath}");

        await initialize(cancellationToken);
        await marker.WriteAsync(new byte[] { 1 }, cancellationToken);
        marker.Flush(flushToDisk: true);
    }
}
````

## OrderManagement/OrderManagement.Infrastructure/Persistence/DatabaseSeeder.cs

````csharp
using Microsoft.EntityFrameworkCore;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext dbContext, CancellationToken ct = default)
    {
        if (!await dbContext.Technicians.AnyAsync(ct))
        {
            var alex = Technician.Create("Alex Morgan", "alex.morgan@workorderhub.local", "Electrical");
            var priya = Technician.Create("Priya Shah", "priya.shah@workorderhub.local", "HVAC");
            var jordan = Technician.Create("Jordan Lee", "jordan.lee@workorderhub.local", "Plumbing");

            alex.MarkBusy();
            await dbContext.Technicians.AddRangeAsync([alex, priya, jordan], ct);
            await dbContext.SaveChangesAsync(ct);
        }

        var technicians = await dbContext.Technicians
            .OrderBy(x => x.FullName)
            .ToListAsync(ct);

        var seedWorkOrders = new[]
        {
            (Title: "Repair lobby lighting", Description: "Three lobby ceiling lights are flickering.", Priority: WorkOrderPriority.High, AssignedName: "Alex Morgan"),
            (Title: "Inspect conference room HVAC", Description: "The room temperature remains above the thermostat setting.", Priority: WorkOrderPriority.Medium, AssignedName: "Priya Shah"),
            (Title: "Fix restroom sink leak", Description: "A slow water leak is visible below the restroom sink.", Priority: WorkOrderPriority.Critical, AssignedName: (string?)null),
            (Title: "Annual equipment inspection", Description: "Complete the annual preventive-maintenance inspection.", Priority: WorkOrderPriority.Low, AssignedName: (string?)null)
        };

        foreach (var seed in seedWorkOrders)
        {
            if (await dbContext.WorkOrders.AnyAsync(x => x.Title == seed.Title, ct))
                continue;

            var technician = technicians.FirstOrDefault(x => x.FullName == seed.AssignedName);
            var workOrder = WorkOrder.Create(seed.Title, seed.Description, seed.Priority);

            if (technician is not null)
            {
                workOrder.AssignTechnician(technician.Id, technician.FullName);
                if (technician.Status == TechnicianStatus.Available)
                    technician.MarkBusy();
            }

            await dbContext.WorkOrders.AddAsync(workOrder, ct);
        }

        await dbContext.SaveChangesAsync(ct);
    }
}
````

## OrderManagement/OrderManagement.Infrastructure/Persistence/Repository.cs

````csharp
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions;
using OrderManagement.Domain.Common;

namespace OrderManagement.Infrastructure.Persistence
{
    public class Repository<T>(AppDbContext dbContext) : IRepository<T> where T : Entity
    {
        protected AppDbContext DbContext { get; } = dbContext;
        protected DbSet<T> DbSet { get; } = dbContext.Set<T>();

        public async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            await DbSet.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);

        public async Task<T?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default) =>
            await DbSet.FirstOrDefaultAsync(e => e.Id == id, ct);

        public void Add(T entity) => DbSet.Add(entity);

        public void Update(T entity) => DbSet.Update(entity);

        public void Remove(T entity) => DbSet.Remove(entity);
    }
}
````

## OrderManagement/OrderManagement.Infrastructure/Persistence/TechnicianRepository.cs

````csharp
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Infrastructure.Persistence
{
    public class TechnicianRepository(AppDbContext dbContext) : Repository<Technician>(dbContext), ITechnicianRepository
    {
        public async Task<Technician?> GetByEmailAsync(string email, CancellationToken ct = default)
        {
            var normalizedEmail = email.Trim().ToLowerInvariant();
            return await DbContext.Technicians
                .FirstOrDefaultAsync(x => x.Email.Value == normalizedEmail, ct);
        }

        public async Task<IReadOnlyList<Technician>> GetAllAsync(CancellationToken ct = default) =>
            await DbContext.Technicians
                .AsNoTracking()
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync(ct);

        public async Task<PagedResult<Technician>> GetPagedAsync(TechnicianQueryParameters query, CancellationToken ct = default)
        {
            var pageNumber = Math.Max(1, query.PageNumber);
            var pageSize = Math.Clamp(query.PageSize, 1, 100);

            IQueryable<Technician> q = DbContext.Technicians.AsNoTracking();

            if (query.Status.HasValue)
                q = q.Where(x => x.Status == query.Status.Value);

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.Trim();
                q = q.Where(x =>
                    x.FullName.Contains(term) ||
                    x.Email.Value.Contains(term) ||
                    (x.Specialty != null && x.Specialty.Contains(term)));
            }

            var totalCount = await q.CountAsync(ct);

            var items = await q
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            return new PagedResult<Technician>(items, pageNumber, pageSize, totalCount);
        }
    }
}
````

## OrderManagement/OrderManagement.Infrastructure/Persistence/UnitOfWork.cs

````csharp
using OrderManagement.Application.Abstractions;

namespace OrderManagement.Infrastructure.Persistence
{
    public class UnitOfWork(AppDbContext dbContext) : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            dbContext.SaveChangesAsync(cancellationToken);
    }
}
````

## OrderManagement/OrderManagement.Infrastructure/Persistence/WorkOrderRepository.cs

````csharp
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Infrastructure.Persistence
{
    public class WorkOrderRepository(AppDbContext dbContext) : Repository<WorkOrder>(dbContext), IWorkOrderRepository
    {
        public async Task<IReadOnlyList<WorkOrder>> GetAllAsync(CancellationToken ct = default) =>
            await DbContext.WorkOrders
                .AsNoTracking()
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync(ct);

        public async Task<PagedResult<WorkOrder>> GetPagedAsync(WorkOrderQueryParameters query, CancellationToken ct = default)
        {
            var pageNumber = Math.Max(1, query.PageNumber);
            var pageSize = Math.Clamp(query.PageSize, 1, 100);

            IQueryable<WorkOrder> q = DbContext.WorkOrders.AsNoTracking();

            if (query.Status.HasValue)
                q = q.Where(x => x.Status == query.Status.Value);

            if (query.Priority.HasValue)
                q = q.Where(x => x.Priority == query.Priority.Value);

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.Trim();
                q = q.Where(x => x.Title.Contains(term) || (x.Description != null && x.Description.Contains(term)));
            }

            var totalCount = await q.CountAsync(ct);

            var items = await q
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            return new PagedResult<WorkOrder>(items, pageNumber, pageSize, totalCount);
        }

        public Task<bool> HasOtherInProgressAssignmentsAsync(
            Guid technicianId,
            Guid excludingWorkOrderId,
            CancellationToken ct = default) =>
            DbContext.WorkOrders.AnyAsync(
                x => x.TechnicianId == technicianId &&
                     x.Id != excludingWorkOrderId &&
                     x.Status == WorkOrderStatus.InProgress,
                ct);
    }
}
````
