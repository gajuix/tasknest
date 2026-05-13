using System.Linq.Expressions;
using TaskNest.Core.Entities;

namespace TaskNest.Core.Interfaces;

/// <summary>Tüm entity'ler için temel CRUD operasyonlarını tanımlar.</summary>
public interface IGenericRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);
    Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);
    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);
    Task<int> CountAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);
    Task<T> AddAsync(T entity, CancellationToken ct = default);
    void Update(T entity);
    /// <summary>Soft delete — SaveChanges'te IsDeleted=true'ya çevrilir.</summary>
    void Remove(T entity);
    /// <summary>Hard delete — HardDeleteIds marker ile gerçek DB silme yapılır.</summary>
    void HardRemove(T entity);
    IQueryable<T> Query();
}
