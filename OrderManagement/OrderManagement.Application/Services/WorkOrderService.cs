using FluentValidation;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;
using OrderManagement.Domain.Exceptions;

namespace OrderManagement.Application.Services
{
    public class WorkOrderService(IWorkOrderRepository workOrderRepository, ITechnicianRepository technicianRepository, IUnitOfWork unitOfWork, IValidator<CreateWorkOrderRequest> createValidator, IValidator<UpdateWorkOrderRequest> updateValidator) : IWorkOrderService
    {
        public async Task<IReadOnlyList<WorkOrderResponse>> GetAllAsync(CancellationToken ct = default)
        {
            var items = await workOrderRepository.GetAllAsync(ct);
            return items.Select(ToResponse).ToList();
        }

        public async Task<WorkOrderResponse?> GetByIdAsync(Guid id, CancellationToken ct = default)
        {
            var entity = await workOrderRepository.GetByIdAsync(id, ct);
            return entity is null ? null : ToResponse(entity);
        }

        public async Task<PagedResult<WorkOrderResponse>> GetPagedAsync(
        WorkOrderQueryParameters query,
        CancellationToken ct = default)
        {
            var paged = await workOrderRepository.GetPagedAsync(query, ct);
            var mapped = paged.Items.Select(ToResponse).ToList();
            return new PagedResult<WorkOrderResponse>(mapped, paged.PageNumber, paged.PageSize, paged.TotalCount);
        }

        public async Task<WorkOrderResponse?> AssignTechnicianAsync(
            Guid workOrderId,
            Guid technicianId,
            CancellationToken ct = default)
        {
            var workOrder = await workOrderRepository.GetTrackedByIdAsync(workOrderId, ct);
            var technician = await technicianRepository.GetTrackedByIdAsync(technicianId, ct);
            if (workOrder is null || technician is null)
                return null;

            if (technician.Status == TechnicianStatus.Inactive)
                throw new OrderManagement.Domain.Exceptions.DomainException("Inactive technicians cannot be assigned work orders.");

            var previousTechnicianId = workOrder.TechnicianId;
            workOrder.AssignTechnician(technician.Id, technician.FullName);
            technician.MarkBusy();
            if (previousTechnicianId != technician.Id)
                await MarkTechnicianAvailableIfUnassignedAsync(previousTechnicianId, workOrder.Id, ct);

            await unitOfWork.SaveChangesAsync(ct);
            return ToResponse(workOrder);
        }

        public async Task<WorkOrderResponse?> UnassignTechnicianAsync(
            Guid workOrderId,
            CancellationToken ct = default)
        {
            var workOrder = await workOrderRepository.GetTrackedByIdAsync(workOrderId, ct);
            if (workOrder is null)
                return null;

            var technicianId = workOrder.TechnicianId;
            workOrder.UnassignTechnician();
            await MarkTechnicianAvailableIfUnassignedAsync(technicianId, workOrder.Id, ct);
            await unitOfWork.SaveChangesAsync(ct);
            return ToResponse(workOrder);
        }

        public async Task<WorkOrderResponse> CreateAsync(
            CreateWorkOrderRequest request,
            CancellationToken ct = default)
        {
            await createValidator.ValidateAndThrowAsync(request, ct);

            Technician? technician = null;
            if (request.TechnicianId is Guid technicianId)
            {
                technician = await technicianRepository.GetTrackedByIdAsync(technicianId, ct);
                if (technician is null)
                    throw new DomainException("The selected technician does not exist.");

                if (technician.Status == TechnicianStatus.Inactive)
                    throw new DomainException("Inactive technicians cannot be assigned work orders.");
            }

            var entity = WorkOrder.Create(request.Title, request.Description, request.Priority);
            if (technician is not null)
            {
                entity.AssignTechnician(technician.Id, technician.FullName);
                technician.MarkBusy();
            }

            workOrderRepository.Add(entity);
            await unitOfWork.SaveChangesAsync(ct);

            return ToResponse(entity);
        }

        public async Task<WorkOrderResponse?> UpdateAsync(
            Guid id,
            UpdateWorkOrderRequest request,
            CancellationToken ct = default)
        {
            await updateValidator.ValidateAndThrowAsync(request, ct);

            var entity = await workOrderRepository.GetTrackedByIdAsync(id, ct);
            if (entity is null)
                return null;

            var technicianId = entity.TechnicianId;
            entity.Update(
                request.Title,
                request.Description,
                request.Status,
                request.Priority);

            if (request.Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled)
                await MarkTechnicianAvailableIfUnassignedAsync(technicianId, entity.Id, ct);

            workOrderRepository.Update(entity);
            await unitOfWork.SaveChangesAsync(ct);
            return ToResponse(entity);
        }

        public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
        {
            var entity = await workOrderRepository.GetTrackedByIdAsync(id, ct);
            if (entity is null)
                return false;

            var technicianId = entity.TechnicianId;
            workOrderRepository.Remove(entity);
            await MarkTechnicianAvailableIfUnassignedAsync(technicianId, entity.Id, ct);
            await unitOfWork.SaveChangesAsync(ct);
            return true;
        }

        private async Task MarkTechnicianAvailableIfUnassignedAsync(
            Guid? technicianId,
            Guid excludingWorkOrderId,
            CancellationToken ct)
        {
            if (technicianId is not Guid id)
                return;

            var technician = await technicianRepository.GetTrackedByIdAsync(id, ct);
            if (technician?.Status == TechnicianStatus.Busy &&
                !await workOrderRepository.HasOtherInProgressAssignmentsAsync(id, excludingWorkOrderId, ct))
            {
                technician.MarkAvailable();
            }
        }

        private static WorkOrderResponse ToResponse(WorkOrder x) => new(
            x.Id,
            x.Title,
            x.Description,
            x.Status,
            x.Priority,
            x.AssignedTo,
            x.TechnicianId,
            x.CreatedAt,
            x.UpdatedAt);
    }
}
