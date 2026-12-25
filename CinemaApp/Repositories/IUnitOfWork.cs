namespace CinemaApp.Repositories;

public interface IUnitOfWork
{
    IMovieRepository Movies { get; }
    IApplicationRepository<T> Repository<T>() where T : class;
    Task<int> CompleteAsync();

    /// <summary>
    /// Applique la modification puis enregistre. En cas de conflit de concurrence, relit la base et recommence.
    /// À réserver aux modifications qui restent valables quel que soit l'état relu.
    /// Faux si la ligne a été supprimée entre-temps.
    /// </summary>
    Task<bool> CompleteWithRetryAsync(Action change);
}
