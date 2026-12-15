using Microsoft.EntityFrameworkCore;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    private const int TargetTechnicianCount = 20;
    private const int TargetWorkOrderCount = 50;

    private static readonly (string FullName, string Email, string Specialty)[] TechnicianSeeds =
    [
        ("Alex Morgan", "alex.morgan@workorderhub.local", "Electrical"),
        ("Priya Shah", "priya.shah@workorderhub.local", "HVAC"),
        ("Jordan Lee", "jordan.lee@workorderhub.local", "Plumbing"),
        ("Taylor Brooks", "taylor.brooks@workorderhub.local", "Electrical"),
        ("Morgan Chen", "morgan.chen@workorderhub.local", "HVAC"),
        ("Casey Patel", "casey.patel@workorderhub.local", "Plumbing"),
        ("Riley Adams", "riley.adams@workorderhub.local", "General Maintenance"),
        ("Jamie Rivera", "jamie.rivera@workorderhub.local", "Electrical"),
        ("Avery Kim", "avery.kim@workorderhub.local", "HVAC"),
        ("Cameron Diaz", "cameron.diaz@workorderhub.local", "Plumbing"),
        ("Drew Wilson", "drew.wilson@workorderhub.local", "Electrical"),
        ("Skyler Nguyen", "skyler.nguyen@workorderhub.local", "HVAC"),
        ("Quinn Foster", "quinn.foster@workorderhub.local", "General Maintenance"),
        ("Reese Turner", "reese.turner@workorderhub.local", "Plumbing"),
        ("Parker Singh", "parker.singh@workorderhub.local", "Electrical"),
        ("Rowan Clark", "rowan.clark@workorderhub.local", "HVAC"),
        ("Hayden Lewis", "hayden.lewis@workorderhub.local", "Plumbing"),
        ("Emerson Scott", "emerson.scott@workorderhub.local", "General Maintenance"),
        ("Finley Baker", "finley.baker@workorderhub.local", "Electrical"),
        ("Dakota Reed", "dakota.reed@workorderhub.local", "HVAC")
    ];

    private static readonly (string Title, string Description, WorkOrderPriority Priority, string? AssignedEmail)[] InitialWorkOrders =
    [
        ("Repair lobby lighting", "Three lobby ceiling lights are flickering.", WorkOrderPriority.High, "alex.morgan@workorderhub.local"),
        ("Inspect conference room HVAC", "The room temperature remains above the thermostat setting.", WorkOrderPriority.Medium, "priya.shah@workorderhub.local"),
        ("Fix restroom sink leak", "A slow water leak is visible below the restroom sink.", WorkOrderPriority.Critical, null),
        ("Annual equipment inspection", "Complete the annual preventive-maintenance inspection.", WorkOrderPriority.Low, null)
    ];

    private static readonly (string Title, string Description, WorkOrderPriority Priority)[] WorkOrderTemplates =
    [
        ("Replace air filters", "Replace the HVAC air filters and verify airflow.", WorkOrderPriority.Medium),
        ("Repair electrical outlet", "Inspect and repair the reported electrical outlet.", WorkOrderPriority.High),
        ("Service plumbing fixtures", "Inspect the plumbing fixtures and repair any leaks.", WorkOrderPriority.Medium),
        ("Test emergency lighting", "Test emergency lights and replace any failed units.", WorkOrderPriority.High),
        ("Inspect fire doors", "Check door operation, seals, and safety hardware.", WorkOrderPriority.Critical),
        ("Repair door hardware", "Repair the door closer and verify secure operation.", WorkOrderPriority.Low),
        ("Check water pressure", "Measure water pressure and investigate irregular readings.", WorkOrderPriority.Medium),
        ("Service ventilation fan", "Inspect the ventilation fan and clear obstructions.", WorkOrderPriority.Medium),
        ("Repair ceiling tiles", "Replace damaged ceiling tiles and inspect for moisture.", WorkOrderPriority.Low),
        ("Inspect safety equipment", "Inspect safety equipment and record any required repairs.", WorkOrderPriority.High)
    ];

    private static readonly string[] Areas =
    [
        "North Wing",
        "South Wing",
        "Main Lobby",
        "Conference Center",
        "Warehouse"
    ];

    public static async Task SeedAsync(AppDbContext dbContext, CancellationToken ct = default)
    {
        var technicians = await dbContext.Technicians
            .OrderBy(x => x.FullName)
            .ToListAsync(ct);
        var technicianEmails = technicians
            .Select(x => x.Email.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var seed in TechnicianSeeds)
        {
            if (technicians.Count >= TargetTechnicianCount)
                break;

            if (!technicianEmails.Add(seed.Email))
                continue;

            var technician = Technician.Create(seed.FullName, seed.Email, seed.Specialty);
            technicians.Add(technician);
            dbContext.Technicians.Add(technician);
        }

        if (technicians.Count < TargetTechnicianCount)
            throw new InvalidOperationException("Unable to seed the required number of technicians.");

        await dbContext.SaveChangesAsync(ct);

        var techniciansByEmail = technicians.ToDictionary(
            x => x.Email.Value,
            StringComparer.OrdinalIgnoreCase);
        var workOrderSeeds = CreateWorkOrderSeeds();
        var workOrders = await dbContext.WorkOrders.ToListAsync(ct);
        var workOrdersByTitle = workOrders
            .GroupBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        var assignedTechnicianIds = workOrders
            .Where(x => x.TechnicianId.HasValue)
            .Select(x => x.TechnicianId!.Value)
            .ToHashSet();

        foreach (var seed in workOrderSeeds.Take(InitialWorkOrders.Length))
        {
            var workOrder = GetOrCreateWorkOrder(seed, workOrdersByTitle, dbContext);
            if (seed.AssignedEmail is null || workOrder.TechnicianId.HasValue || IsClosed(workOrder))
                continue;

            if (!techniciansByEmail.TryGetValue(seed.AssignedEmail, out var technician) ||
                technician.Status == TechnicianStatus.Inactive ||
                !assignedTechnicianIds.Add(technician.Id))
            {
                continue;
            }

            Assign(workOrder, technician);
        }

        var remainingTechnicians = technicians
            .Where(x => x.Status != TechnicianStatus.Inactive && !assignedTechnicianIds.Contains(x.Id))
            .ToList();
        var nextTechnician = 0;

        foreach (var seed in workOrderSeeds.Skip(InitialWorkOrders.Length))
        {
            var workOrder = GetOrCreateWorkOrder(seed, workOrdersByTitle, dbContext);
            if (workOrder.TechnicianId.HasValue || IsClosed(workOrder) || nextTechnician >= remainingTechnicians.Count)
                continue;

            var technician = remainingTechnicians[nextTechnician++];
            assignedTechnicianIds.Add(technician.Id);
            Assign(workOrder, technician);
        }

        await dbContext.SaveChangesAsync(ct);
    }

    private static List<(string Title, string Description, WorkOrderPriority Priority, string? AssignedEmail)> CreateWorkOrderSeeds()
    {
        var seeds = InitialWorkOrders.ToList();
        foreach (var template in WorkOrderTemplates)
        {
            foreach (var area in Areas)
            {
                if (seeds.Count == TargetWorkOrderCount)
                    return seeds;

                seeds.Add((
                    $"{template.Title} - {area}",
                    $"{template.Description} Area: {area}.",
                    template.Priority,
                    null));
            }
        }

        throw new InvalidOperationException("Unable to create the required number of work-order seed records.");
    }

    private static WorkOrder GetOrCreateWorkOrder(
        (string Title, string Description, WorkOrderPriority Priority, string? AssignedEmail) seed,
        Dictionary<string, WorkOrder> workOrdersByTitle,
        AppDbContext dbContext)
    {
        if (workOrdersByTitle.TryGetValue(seed.Title, out var existing))
            return existing;

        var workOrder = WorkOrder.Create(seed.Title, seed.Description, seed.Priority);
        dbContext.WorkOrders.Add(workOrder);
        workOrdersByTitle.Add(seed.Title, workOrder);
        return workOrder;
    }

    private static bool IsClosed(WorkOrder workOrder) =>
        workOrder.Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled;

    private static void Assign(WorkOrder workOrder, Technician technician)
    {
        workOrder.AssignTechnician(technician.Id, technician.FullName);
        if (technician.Status == TechnicianStatus.Available)
            technician.MarkBusy();
    }
}
