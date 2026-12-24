using CinemaApp.Models;
using CinemaApp.ViewModels;

namespace CinemaApp.Services;

public interface IMovieService
{
    // 1. Lister les films d'un genre choisi par l'utilisateur (ex: par nom de genre)
    Task<IReadOnlyList<Movie>> GetByGenreNameAsync(string genreName);

    // 2. Lister tous les films par ordre croissant du nom, puis du genre
    Task<IReadOnlyList<Movie>> GetAllOrderedByNameThenGenreAsync();

    // 3. Récupérer les films par GenreId
    Task<IReadOnlyList<Movie>> GetByGenreIdAsync(int genreId);

    // 4. Lister les films disponibles (IsAvailable) d'un genre, avec tri et pagination
    Task<PagedResult<Movie>> GetAvailableByGenrePagedAsync(int genreId, int pageNumber, int pageSize);

    /// <summary>
    /// Requête n°4 : SQL généré avec Skip/Take côté serveur, et avec un ToList() placé trop tôt.
    /// </summary>
    Task<QuerySqlComparisonVm> CompareAvailableByGenreSqlAsync(int genreId, int pageNumber, int pageSize);

    /// <summary>5. Liste des films projetée vers un ViewModel.</summary>
    Task<IReadOnlyList<MovieListItemVm>> GetMovieListAsync();

    /// <summary>6. Nombre de films par genre (genres vides inclus), par effectif décroissant.</summary>
    Task<IReadOnlyList<GenreMovieCountVm>> GetMovieCountByGenreAsync();

    /// <summary>7. Recherche avec filtres optionnels composés dynamiquement.</summary>
    Task<IReadOnlyList<MovieListItemVm>> SearchAsync(string? keyword, int? genreId, bool onlyAvailable);

    /// <summary>8. Vrai uniquement si le genre ne contient aucun film.</summary>
    Task<bool> CanDeleteGenreAsync(int genreId);

    // ── CRUD utilisé par les contrôleurs ─────────────────────────────────────

    /// <summary>Catalogue paginé. sortOrder : name_desc, genre, genre_desc, sinon nom croissant.</summary>
    Task<PagedResult<Movie>> GetPagedAsync(string? sortOrder, int pageNumber, int pageSize);

    /// <summary>Film avec son genre, ou null.</summary>
    Task<Movie?> GetByIdAsync(int id);

    Task CreateAsync(Movie movie);

    /// <summary>Modifie le nom et le genre (IsAvailable est conservé). Faux si le film n'existe pas.</summary>
    Task<bool> UpdateAsync(int id, string name, int genreId);

    Task DeleteAsync(int id);
}    