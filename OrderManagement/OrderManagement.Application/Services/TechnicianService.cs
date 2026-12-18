using FluentValidation;
using Microsoft.Extensions.Caching.Hybrid;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.Mapping;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.Application.Services
{
    public class TechnicianService(ITechnicianRepository technicianRepository, IUnitOfWork unitOfWork, IValidator<CreateTechnicianRequest> createValidator, IValidator<UpdateTechnicianRequest> updateValidator, HybridCache cache) : ITechnicianService
    {
        public async Task<IReadOnlyList<TechnicianResponse>> GetAllAsync(CancellationToken ct = default)
        {
            var items = await technicianRepository.GetAllAsync(ct);
            return items.Select(x => x.ToResponse()).ToList();
        }

        //public async Task<TechnicianResponse?> GetByIdAsync(Guid id, CancellationToken ct = default)
        //{
        //    var entity = await technicianRepository.GetByIdAsync(id, ct);
        //    return entity is null ? null : entity.ToResponse();
        //}

        public async Task<TechnicianResponse?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
                await cache.GetOrCreateAsync(
                        $"technician-{id}",
                        async token => (await technicianRepository.GetByIdAsync(id, token))?.ToResponse(),
                        cancellationToken: ct);

        public async Task<PagedResult<TechnicianResponse>> GetPagedAsync(
            TechnicianQueryParameters query,
            CancellationToken ct = default)
        {
            var paged = await technicianRepository.GetPagedAsync(query, ct);
            var mapped = paged.Items.Select(x => x.ToResponse()).ToList();
            return new PagedResult<TechnicianResponse>(mapped, paged.PageNumber, paged.PageSize, paged.TotalCount);
        }

        public async Task<TechnicianResponse> CreateAsync(
            CreateTechnicianRequest request,
            CancellationToken ct = default)
        {
            await createValidator.ValidateAndThrowAsync(request, ct);

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            if (await technicianRepository.GetByEmailAsync(normalizedEmail, ct) is not null)
                throw new ConflictException("A technician with this email already exists.");

            var entity = Technician.Create(request.FullName, normalizedEmail, request.Specialty);

            technicianRepository.Add(entity);
            await unitOfWork.SaveChangesAsync(ct);

            return entity.ToResponse();
        }

        public async Task<TechnicianResponse?> UpdateAsync(
            Guid id,
            UpdateTechnicianRequest request,
            CancellationToken ct = default)
        {
            await updateValidator.ValidateAndThrowAsync(request, ct);

            var entity = await technicianRepository.GetTrackedByIdAsync(id, ct);
            if (entity is null)
                return null;

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();
            var existing = await technicianRepository.GetByEmailAsync(normalizedEmail, ct);
            if (existing is not null && existing.Id != entity.Id)
                throw new ConflictException("A technician with this email already exists.");

            entity.Update(request.FullName, normalizedEmail, request.Specialty, request.Status);

            technicianRepository.Update(entity);
            await unitOfWork.SaveChangesAsync(ct);
            return entity.ToResponse();
        }

        public async Task<TechnicianResponse?> UpdateStatusAsync(
            Guid id,
            TechnicianStatus status,
            CancellationToken ct = default)
        {
            var entity = await technicianRepository.GetTrackedByIdAsync(id, ct);
            if (entity is null)
                return null;

            entity.ChangeStatus(status);

            technicianRepository.Update(entity);
            await unitOfWork.SaveChangesAsync(ct);
            return entity.ToResponse();
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            var entity = await technicianRepository.GetTrackedByIdAsync(id, ct);
            if (entity is null)
                return false;

            technicianRepository.Remove(entity);
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }
    }
}
