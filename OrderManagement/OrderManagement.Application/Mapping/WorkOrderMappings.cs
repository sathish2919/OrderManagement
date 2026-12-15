using OrderManagement.Application.DTOs;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Mapping
{
    public static class WorkOrderMappings
    {
        public static WorkOrderResponse ToResponse(this WorkOrder workOrder) => new(
            workOrder.Id,
            workOrder.Title,
            workOrder.Description,
            workOrder.Status,
            workOrder.Priority,
            workOrder.AssignedTo,
            workOrder.TechnicianId,
            workOrder.CreatedAt,
            workOrder.UpdatedAt
        );
    }
}
