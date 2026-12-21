using System.Linq.Expressions;

namespace CinemaApp.Repositories;

/// <summary>
/// Repository générique du contexte de location (RentalDbContext, SQL Server).
/// Pendant de IGenericRepository&lt;T&gt; (catalogue) : un repository par contexte (cf. Q1).
/// Aucune méthode n'appelle SaveChanges : c'est le rôle de IRentalUnitOfWork (cf. Q2).
/// </summary>
public interface IRentalRepository<T> where T : class
{
    Task<IReadOnlyList<T>> GetAllAsync();
    Task<T?> GetByIdAsync(object id);
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate);
    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);
}
