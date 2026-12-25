namespace CinemaApp.ViewModels;

/// <summary>Projection d'un film pour les listes (n°5) : l'entité Movie n'est pas exposée.</summary>
public class MovieListItemVm
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string GenreName { get; set; } = "";
    public bool IsAvailable { get; set; }
}

/// <summary>Nombre de films d'un genre (n°6).</summary>
public class GenreMovieCountVm
{
    public int GenreId { get; set; }
    public string GenreName { get; set; } = "";
    public int MovieCount { get; set; }
}

/// <summary>Page de résultats (n°4).</summary>
public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = new List<T>();
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

/// <summary>SQL généré pour la requête n°4 : version différée vs. ToList() trop tôt.</summary>
public class QuerySqlComparisonVm
{
    public string DeferredSql { get; set; } = "";
    public int DeferredRowsLoaded { get; set; }
    public string EarlyToListSql { get; set; } = "";
    public int EarlyToListRowsLoaded { get; set; }
    public int RowsDisplayed { get; set; }
}
