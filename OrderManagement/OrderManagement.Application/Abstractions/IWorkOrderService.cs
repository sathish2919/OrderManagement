using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;

namespace OrderManagement.Application.Abstractions
{
    public interface IWorkOrderService
    {
        Task<IReadOnlyList<WorkOrderResponse>> GetAllAsync(CancellationToken ct = default);
        Task<PagedResult<WorkOrderResponse>> GetPagedAsync(WorkOrderQueryParameters query, CancellationToken ct = default);
        Task<WorkOrderResponse?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<WorkOrderResponse?> AssignTechnicianAsync(Guid workOrderId, Guid technicianId, CancellationToken ct = default);
        Task<WorkOrderResponse?> UnassignTechnicianAsync(Guid workOrderId, CancellationToken ct = default);
        Task<WorkOrderResponse> CreateAsync(CreateWorkOrderRequest request, CancellationToken ct = default);
        Task<WorkOrderResponse?> UpdateAsync(Guid id, UpdateWorkOrderRequest request, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
