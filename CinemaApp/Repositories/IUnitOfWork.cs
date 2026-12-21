namespace CinemaApp.Repositories;

public interface IUnitOfWork : IDisposable
{
    IMovieRepository Movies { get; }
    IGenericRepository<T> Repository<T>() where T : class;
    Task<int> CompleteAsync();
}
