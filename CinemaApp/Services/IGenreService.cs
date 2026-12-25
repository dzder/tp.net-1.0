using CinemaApp.Models;

namespace CinemaApp.Services;

public interface IGenreService
{
    /// <summary>Tous les genres, triés par nom.</summary>
    Task<IReadOnlyList<Genre>> GetAllAsync();
    Task<Genre?> GetByIdAsync(int id);
    Task CreateAsync(Genre genre);

    /// <summary>Faux si le genre n'existe pas.</summary>
    Task<bool> UpdateAsync(int id, string name);

    /// <summary>Requête n°8 : vrai uniquement si le genre ne contient aucun film.</summary>
    Task<bool> CanDeleteGenreAsync(int genreId);

    /// <summary>Faux si le genre contient des films : la suppression en cascade les effacerait.</summary>
    Task<bool> DeleteAsync(int id);
}
