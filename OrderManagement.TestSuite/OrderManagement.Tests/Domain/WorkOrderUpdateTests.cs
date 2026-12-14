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
