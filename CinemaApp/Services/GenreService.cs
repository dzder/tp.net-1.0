using CinemaApp.Models;
using CinemaApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public class GenreService : IGenreService
{
    private readonly IUnitOfWork _catalog;   // ApplicationDbContext (CinemaDb)

    public GenreService(IUnitOfWork catalog)
    {
        _catalog = catalog;
    }

    public async Task<IReadOnlyList<Genre>> GetAllAsync()
        => await _catalog.Repository<Genre>().Query()
            .OrderBy(g => g.Name)
            .ToListAsync();

    public async Task CreateAsync(Genre genre)
    {
        await _catalog.Repository<Genre>().AddAsync(genre);
        await _catalog.CompleteAsync();
    }
}
