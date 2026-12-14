using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Abstractions
{
    public interface ITechnicianService
    {
        Task<IReadOnlyList<TechnicianResponse>> GetAllAsync(CancellationToken ct = default);
        Task<TechnicianResponse?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<PagedResult<TechnicianResponse>> GetPagedAsync(TechnicianQueryParameters query, CancellationToken ct = default);
        Task<TechnicianResponse> CreateAsync(CreateTechnicianRequest request, CancellationToken ct = default);
        Task<TechnicianResponse?> UpdateAsync(Guid id, UpdateTechnicianRequest request, CancellationToken ct = default);
        Task<TechnicianResponse?> UpdateStatusAsync(Guid id, TechnicianStatus status, CancellationToken ct = default);
        Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    }
}
