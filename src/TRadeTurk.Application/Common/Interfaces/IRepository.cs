using System.Linq.Expressions;
using TRadeTurk.Domain.Common;

namespace TRadeTurk.Application.Common.Interfaces;

public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);
    /// <summary>Returns one page of matching entities, newest first (ordered by CreatedAt), evaluated in the database.</summary>
    Task<IReadOnlyList<T>> FindPageAsync(Expression<Func<T, bool>> predicate, int skip, int take, CancellationToken cancellationToken = default);
    Task AddAsync(T entity, CancellationToken cancellationToken = default);
    void Update(T entity);
    void Delete(T entity);
}
