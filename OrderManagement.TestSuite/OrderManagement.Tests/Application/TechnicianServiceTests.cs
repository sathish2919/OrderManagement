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

        var exception = await Assert.ThrowsAsync<ConflictException>(() =>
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

        await Assert.ThrowsAsync<ConflictException>(() => service.UpdateAsync(first.Id,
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
