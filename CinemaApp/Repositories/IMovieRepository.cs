using CinemaApp.Models;

namespace CinemaApp.Repositories;

public interface IMovieRepository : IApplicationRepository<Movie>
{
    Task<IReadOnlyList<Movie>> GetByGenreAsync(int genreId);
    Task<IReadOnlyList<Movie>> GetAvailableAsync();
}
