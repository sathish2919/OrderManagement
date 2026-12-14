using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.QueryParameters
{
    public sealed record WorkOrderQueryParameters(
    WorkOrderStatus? Status = null,
    WorkOrderPriority? Priority = null,
    string? Search = null,
    int PageNumber = 1,
    int PageSize = 10);
}
