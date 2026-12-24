namespace CinemaApp.Repositories;

public interface IUnitOfWork
{
    IMovieRepository Movies { get; }
    IApplicationRepository<T> Repository<T>() where T : class;
    Task<int> CompleteAsync();
}
