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
