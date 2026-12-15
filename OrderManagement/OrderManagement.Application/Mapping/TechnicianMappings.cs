using OrderManagement.Application.DTOs;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Application.Mapping
{
    public static class TechnicianMappings
    {
        public static TechnicianResponse ToResponse(this Technician technician) => new(
            technician.Id,
            technician.FullName,
            technician.Email.Value,
            technician.Specialty,
            technician.Status,
            technician.CreatedAt,
            technician.UpdatedAt
            );
    }
}
