using OrderManagement.Domain.Common;

namespace OrderManagement.Application.Abstractions
{
    public interface IRepository<T> where T : AggregateRoot
    {
        Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default);
        Task<T?> GetTrackedByIdAsync(Guid id, CancellationToken ct = default);
        void Add(T entity);
        void Update(T entity);
        void Remove(T entity);
    }
}
