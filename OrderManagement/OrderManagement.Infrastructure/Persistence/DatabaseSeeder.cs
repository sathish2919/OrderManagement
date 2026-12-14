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
