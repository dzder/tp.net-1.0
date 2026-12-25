using CinemaApp.Models;
using CinemaApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public class GenreService : IGenreService
{
    private readonly IUnitOfWork _catalog;   // ApplicationDbContext (CinemaDb)
    private readonly IMovieService _movieService;

    public GenreService(IUnitOfWork catalog, IMovieService movieService)
    {
        _catalog = catalog;
        _movieService = movieService;
    }

    public async Task<IReadOnlyList<Genre>> GetAllAsync()
        => await _catalog.Repository<Genre>().Query()
            .OrderBy(g => g.Name)
            .ToListAsync();

    public Task<Genre?> GetByIdAsync(int id)
        => _catalog.Repository<Genre>().GetByIdAsync(id);

    public async Task CreateAsync(Genre genre)
    {
        await _catalog.Repository<Genre>().AddAsync(genre);
        await _catalog.CompleteAsync();
    }

    public async Task<bool> UpdateAsync(int id, string name)
    {
        var genre = await GetByIdAsync(id);
        if (genre is null) return false;

        genre.Name = name;
        await _catalog.CompleteAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        if (!await _movieService.CanDeleteGenreAsync(id)) return false;

        var genre = await GetByIdAsync(id);
        if (genre is null) return true; // déjà supprimé

        _catalog.Repository<Genre>().Remove(genre);
        await _catalog.CompleteAsync();
        return true;
    }
}
