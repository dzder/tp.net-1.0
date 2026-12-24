using CinemaApp.Data;
using CinemaApp.Models;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Repositories;

public class MovieRepository : ApplicationRepository<Movie>, IMovieRepository
{
    public MovieRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Movie>> GetByGenreAsync(int genreId)
        => await _dbSet
            .AsNoTracking()
            .Where(m => m.GenreId == genreId)
            .ToListAsync();

    public async Task<IReadOnlyList<Movie>> GetAvailableAsync()
        => await _dbSet
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable)
            .ToListAsync();
}
