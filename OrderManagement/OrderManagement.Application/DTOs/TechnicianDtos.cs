using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.DTOs
{
    public sealed record CreateTechnicianRequest(
        string FullName,
        string Email,
        string? Specialty
    );

    public sealed record UpdateTechnicianRequest(
        string FullName,
        string Email,
        string? Specialty,
        TechnicianStatus Status
    );

    public sealed record UpdateTechnicianStatusRequest(TechnicianStatus Status);

    public sealed record TechnicianResponse(
        Guid Id,
        string FullName,
        string Email,
        string? Specialty,
        TechnicianStatus Status,
        DateTime CreatedAt,
        DateTime? UpdatedAt
    );
}
