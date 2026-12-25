using CinemaApp.Models;
using CinemaApp.Repositories;
using CinemaApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public class MovieService : IMovieService
{
    private const int MaxPageSize = 50;

    private readonly IUnitOfWork _catalog;   // ApplicationDbContext (CinemaDb)

    public MovieService(IUnitOfWork catalog)
    {
        _catalog = catalog;
    }

    // 1. Lister les films d'un genre choisi par l'utilisateur
    // La casse est ignorée par la collation par défaut de SQL Server (CI).
    public async Task<IReadOnlyList<Movie>> GetByGenreNameAsync(string genreName)
        => await _catalog.Movies.Query()
            .Include(m => m.Genre)
            .Where(m => m.Genre!.Name == genreName)
            .OrderBy(m => m.Name)
            .ToListAsync();

    // 2. Lister tous les films par ordre croissant du nom, puis (ThenBy) du genre
    public async Task<IReadOnlyList<Movie>> GetAllOrderedByNameThenGenreAsync()
        => await _catalog.Movies.Query()
            .Include(m => m.Genre)
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .ToListAsync();

    // 3. Récupérer les films par GenreId
    public async Task<IReadOnlyList<Movie>> GetByGenreIdAsync(int genreId)
        => await _catalog.Movies.Query()
            .Include(m => m.Genre)
            .Where(m => m.GenreId == genreId)
            .ToListAsync();

    // 4. Lister les films disponibles (IsAvailable) d'un genre, avec tri et pagination
    public async Task<PagedResult<Movie>> GetAvailableByGenrePagedAsync(
        int genreId,
        int pageNumber,
        int pageSize)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = AvailableByGenre(genreId);
        var totalCount = await query.CountAsync();

        // Skip/Take avant ToListAsync : la pagination est faite par SQL Server.
        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<Movie>
        {
            Items = items,
            Page = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    // 4 bis. Même requête, avec Skip/Take avant puis après la matérialisation
    public async Task<QuerySqlComparisonVm> CompareAvailableByGenreSqlAsync(
        int genreId,
        int pageNumber,
        int pageSize)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var skip = (pageNumber - 1) * pageSize;

        var query = AvailableByGenre(genreId);

        // Version correcte : Skip/Take font partie de la requête SQL (OFFSET ... FETCH).
        var deferred = query.Skip(skip).Take(pageSize);
        var deferredItems = await deferred.ToListAsync();

        // ToList() trop tôt : le SQL n'a pas de pagination, toutes les lignes du genre sont
        // chargées, puis Skip/Take s'exécutent en mémoire (LINQ to Objects).
        var loaded = await query.ToListAsync();
        var earlyItems = loaded.Skip(skip).Take(pageSize).ToList();

        return new QuerySqlComparisonVm
        {
            DeferredSql = deferred.ToQueryString(),
            DeferredRowsLoaded = deferredItems.Count,
            EarlyToListSql = query.ToQueryString(),
            EarlyToListRowsLoaded = loaded.Count,
            RowsDisplayed = earlyItems.Count
        };
    }

    // 5. Projection vers un ViewModel (Select : pas besoin d'Include)
    public async Task<IReadOnlyList<MovieListItemVm>> GetMovieListAsync()
        => await ToListItems(_catalog.Movies.Query()).ToListAsync();

    // 6. Nombre de films par genre : on part de Genre pour inclure les genres sans film
    public async Task<IReadOnlyList<GenreMovieCountVm>> GetMovieCountByGenreAsync()
        => await _catalog.Repository<Genre>().Query()
            .Select(g => new GenreMovieCountVm
            {
                GenreId = g.Id,
                GenreName = g.Name,
                MovieCount = g.Movies.Count()
            })
            .OrderByDescending(x => x.MovieCount)
            .ThenBy(x => x.GenreName)
            .ToListAsync();

    // 7. Recherche : chaque filtre renseigné ajoute un Where à la requête
    public async Task<IReadOnlyList<MovieListItemVm>> SearchAsync(
        string? keyword,
        int? genreId,
        bool onlyAvailable)
    {
        var query = _catalog.Movies.Query();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            query = query.Where(m => m.Name.Contains(term));
        }

        if (genreId is not null)
            query = query.Where(m => m.GenreId == genreId);

        if (onlyAvailable)
            query = query.Where(m => m.IsAvailable);

        return await ToListItems(query).ToListAsync();
    }

    // 8. Un genre n'est supprimable que s'il ne contient aucun film
    public async Task<bool> CanDeleteGenreAsync(int genreId)
        => !await _catalog.Movies.Query().AnyAsync(m => m.GenreId == genreId);

    // ── CRUD utilisé par les contrôleurs ─────────────────────────────────────

    public async Task<PagedResult<Movie>> GetPagedAsync(string? sortOrder, int pageNumber, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = _catalog.Movies.Query().Include(m => m.Genre);
        var totalCount = await query.CountAsync();

        // Une page au-delà de la dernière renvoie la dernière page.
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        pageNumber = Math.Clamp(pageNumber, 1, totalPages);

        var sorted = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name),
            "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _ => query.OrderBy(m => m.Name)
        };

        var items = await sorted
            .ThenBy(m => m.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<Movie>
        {
            Items = items,
            Page = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<Movie?> GetByIdAsync(int id)
        => await _catalog.Movies.Query()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

    public async Task CreateAsync(Movie movie)
    {
        await _catalog.Movies.AddAsync(movie);
        await _catalog.CompleteAsync();
    }

    public async Task<bool> UpdateAsync(int id, string name, int genreId)
    {
        var movie = await _catalog.Movies.GetByIdAsync(id);
        if (movie is null) return false;

        // Une location simultanée ne gêne pas l'édition : on réessaie sans toucher à IsAvailable.
        return await _catalog.CompleteWithRetryAsync(() =>
        {
            movie.Name = name;
            movie.GenreId = genreId;
        });
    }

    public async Task DeleteAsync(int id)
    {
        var movie = await _catalog.Movies.GetByIdAsync(id);
        if (movie is null) return;

        await _catalog.CompleteWithRetryAsync(() => _catalog.Movies.Remove(movie));
    }

    // Requête de base du n°4. ThenBy(Id) rend l'ordre stable entre les pages
    // quand deux films ont le même nom.
    private IQueryable<Movie> AvailableByGenre(int genreId)
        => _catalog.Movies.Query()
            .Include(m => m.Genre)
            .Where(m => m.GenreId == genreId && m.IsAvailable)
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Id);

    private static IQueryable<MovieListItemVm> ToListItems(IQueryable<Movie> query)
        => query
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm
            {
                Id = m.Id,
                Name = m.Name,
                GenreName = m.Genre!.Name,
                IsAvailable = m.IsAvailable
            });
}
