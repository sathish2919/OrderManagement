using Microsoft.EntityFrameworkCore;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.Tests.TestSupport;

namespace OrderManagement.Tests.Infrastructure;

public sealed class DatabaseSeederTests
{
    [Fact]
    public async Task SeedAsync_CreatesTwentyTechniciansAndFiftyWorkOrdersWithDistinctAssignments_AndIsIdempotent()
    {
        await using var database = await TestDatabase.CreateAsync();

        await DatabaseSeeder.SeedAsync(database.Context);

        Assert.Equal(20, await database.Context.Technicians.CountAsync());
        Assert.Equal(50, await database.Context.WorkOrders.CountAsync());
        Assert.True(await database.Context.WorkOrders
            .Where(x => x.TechnicianId.HasValue)
            .Select(x => x.TechnicianId)
            .Distinct()
            .CountAsync() >= 15);

        await DatabaseSeeder.SeedAsync(database.Context);

        Assert.Equal(20, await database.Context.Technicians.CountAsync());
        Assert.Equal(50, await database.Context.WorkOrders.CountAsync());
    }
}
