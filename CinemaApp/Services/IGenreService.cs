using CinemaApp.Models;

namespace CinemaApp.Services;

public interface IGenreService
{
    /// <summary>Tous les genres, triés par nom.</summary>
    Task<IReadOnlyList<Genre>> GetAllAsync();
    Task CreateAsync(Genre genre);
}
