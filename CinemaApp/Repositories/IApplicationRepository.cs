namespace CinemaApp.Repositories;

/// <summary>Repository du catalogue (ApplicationDbContext).</summary>
public interface IApplicationRepository<T> : IGenericRepository<T> where T : class
{
}
