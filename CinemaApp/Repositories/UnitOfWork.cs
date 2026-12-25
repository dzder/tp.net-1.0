using CinemaApp.Data;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private const int MaxAttempts = 3;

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

    public async Task<bool> CompleteWithRetryAsync(Action change)
    {
        for (var attempt = 1; ; attempt++)
        {
            change();
            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException ex) when (attempt < MaxAttempts)
            {
                foreach (var entry in ex.Entries)
                {
                    await entry.ReloadAsync();
                    if (entry.State == EntityState.Detached) return false; // ligne supprimée
                }
            }
        }
    }
}
