using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions;
using OrderManagement.Application.DTOs;
using OrderManagement.Application.QueryParameters;
using OrderManagement.Domain.Entities;

namespace OrderManagement.Infrastructure.Persistence
{
    public class TechnicianRepository(AppDbContext dbContext) : Repository<Technician>(dbContext), ITechnicianRepository
    {
        public async Task<Technician?> GetByEmailAsync(string email, CancellationToken ct = default)
        {
            var normalizedEmail = email.Trim().ToLowerInvariant();
            return await DbContext.Technicians
                .FirstOrDefaultAsync(x => x.Email.Value == normalizedEmail, ct);
        }

        public async Task<IReadOnlyList<Technician>> GetAllAsync(CancellationToken ct = default) =>
            await DbContext.Technicians
                .AsNoTracking()
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync(ct);

        public async Task<PagedResult<Technician>> GetPagedAsync(TechnicianQueryParameters query, CancellationToken ct = default)
        {
            var pageNumber = Math.Max(1, query.PageNumber);
            var pageSize = Math.Clamp(query.PageSize, 1, 100);

            IQueryable<Technician> q = DbContext.Technicians.AsNoTracking();

            if (query.Status.HasValue)
                q = q.Where(x => x.Status == query.Status.Value);

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                var term = query.Search.Trim();
                q = q.Where(x =>
                    x.FullName.Contains(term) ||
                    x.Email.Value.Contains(term) ||
                    (x.Specialty != null && x.Specialty.Contains(term)));
            }

            var totalCount = await q.CountAsync(ct);

            var items = await q
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);

            return new PagedResult<Technician>(items, pageNumber, pageSize, totalCount);
        }
    }
}
