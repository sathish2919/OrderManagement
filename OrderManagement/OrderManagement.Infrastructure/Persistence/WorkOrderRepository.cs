using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Infrastructure.Persistence
{
    public class WorkOrderRepository(AppDbContext dbContext) : Repository<WorkOrder>(dbContext), IWorkOrderRepository
    {
        public async Task<IReadOnlyList<WorkOrder>> GetAllAsync(CancellationToken ct = default) =>
            await DbContext.WorkOrders
                .AsNoTracking()
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync(ct);

        public async Task<PagedResult<WorkOrder>> GetPagedAsync(WorkOrderQueryParameters query, CancellationToken ct = default)
        {
            var pageNumber = Math.Max(1, query.PageNumber);
            var pageSize = Math.Clamp(query.PageSize, 1, 100);

            IQueryable<WorkOrder> q = DbContext.WorkOrders.AsNoTracking();

            if (query.Status.HasValue)
                q = q.Where(x => x.Status == query.Status.Value);

            if (query.Priority.HasValue)
                q = q.Where(x => x.Priority == query.Priority.Value);

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.Trim();
                q = q.Where(x => x.Title.Contains(term) || (x.Description != null && x.Description.Contains(term)));
            }

            var totalCount = await q.CountAsync(ct);

            var items = await q
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            return new PagedResult<WorkOrder>(items, pageNumber, pageSize, totalCount);
        }

        public Task<bool> HasOtherInProgressAssignmentsAsync(
            Guid technicianId,
            Guid excludingWorkOrderId,
            CancellationToken ct = default) =>
            DbContext.WorkOrders.AnyAsync(
                x => x.TechnicianId == technicianId &&
                     x.Id != excludingWorkOrderId &&
                     x.Status == WorkOrderStatus.InProgress,
                ct);
    }
}
