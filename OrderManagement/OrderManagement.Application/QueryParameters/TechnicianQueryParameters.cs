using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.QueryParameters
{
    public sealed record TechnicianQueryParameters(
   TechnicianStatus? Status = null,
   string? Search = null,
   int PageNumber = 1,
   int PageSize = 10);
}
