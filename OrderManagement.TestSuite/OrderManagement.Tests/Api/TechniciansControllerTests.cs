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
