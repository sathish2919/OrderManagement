using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Abstractions
{
    public interface IWorkOrderRepository : IRepository<WorkOrder>
    {
        Task<IReadOnlyList<WorkOrder>> GetAllAsync(CancellationToken ct = default);

        Task<PagedResult<WorkOrder>> GetPagedAsync(WorkOrderQueryParameters query, CancellationToken ct = default);

        Task<bool> HasOtherInProgressAssignmentsAsync(Guid technicianId, Guid excludingWorkOrderId, CancellationToken ct = default);
    }
}
