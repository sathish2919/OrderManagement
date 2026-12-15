using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions;
using OrderManagement.Domain.Common;

namespace OrderManagement.Infrastructure.Persistence
{
    public class Repository<T>(AppDbContext dbContext) : IRepository<T> where T : AggregateRoot
    {
        protected AppDbContext DbContext { get; } = dbContext;
        protected DbSet<T> DbSet { get; } = dbContext.Set<T>();

        public async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            await DbSet.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);

        public async Task<T?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default) =>
            await DbSet.FirstOrDefaultAsync(e => e.Id == id, ct);

        public void Add(T entity) => DbSet.Add(entity);

        public void Update(T entity) => DbSet.Update(entity);

        public void Remove(T entity) => DbSet.Remove(entity);
    }
}
