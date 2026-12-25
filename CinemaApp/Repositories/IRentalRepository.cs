namespace CinemaApp.Repositories;

/// <summary>Repository des locations (RentalDbContext).</summary>
public interface IRentalRepository<T> : IGenericRepository<T> where T : class
{
}
