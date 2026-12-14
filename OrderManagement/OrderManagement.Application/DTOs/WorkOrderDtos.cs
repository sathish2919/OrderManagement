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
