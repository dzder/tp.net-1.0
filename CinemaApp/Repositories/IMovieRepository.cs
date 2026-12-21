using CinemaApp.Models;

namespace CinemaApp.Repositories;

public interface IMovieRepository : IGenericRepository<Movie>
{
    Task<IReadOnlyList<Movie>> GetByGenreAsync(int genreId);
    Task<IReadOnlyList<Movie>> GetAvailableAsync();
}
