using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Abstractions
{
    public interface ITechnicianRepository : IRepository<Technician>
    {
        Task<Technician?> GetByEmailAsync(string email, CancellationToken ct = default);
        Task<IReadOnlyList<Technician>> GetAllAsync(CancellationToken ct = default);

        Task<PagedResult<Technician>> GetPagedAsync(TechnicianQueryParameters query, CancellationToken ct = default);
    }
}
