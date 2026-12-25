using System.Linq.Expressions;

namespace CinemaApp.Repositories;

/// <summary>
/// Opérations communes aux repositories EF Core.
/// </summary>
public interface IGenericRepository<T> where T : class
{
    IQueryable<T> Query();
    Task<IReadOnlyList<T>> GetAllAsync();
    Task<T?> GetByIdAsync(object id);
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}
