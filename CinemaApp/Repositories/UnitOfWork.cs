using CinemaApp.Data;

namespace CinemaApp.Repositories;

public class UnitOfWork : IUnitOfWork
{
    // Le contexte est créé et libéré par le conteneur DI (scoped) : on ne le dispose pas ici.
    private readonly ApplicationDbContext _context;
    private readonly Dictionary<Type, object> _repositories = new();

    public IMovieRepository Movies { get; }

    public UnitOfWork(ApplicationDbContext context, IMovieRepository movies)
    {
        _context = context;
        Movies = movies;
    }

    public IApplicationRepository<T> Repository<T>() where T : class
    {
        var type = typeof(T);
        if (!_repositories.TryGetValue(type, out var repo))
        {
            repo = new ApplicationRepository<T>(_context);
            _repositories[type] = repo;
        }
        return (IApplicationRepository<T>)repo;
    }

    public Task<int> CompleteAsync() => _context.SaveChangesAsync();
}
