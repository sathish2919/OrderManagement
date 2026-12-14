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
