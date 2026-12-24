using CinemaApp.Data;

namespace CinemaApp.Repositories;

public class ApplicationRepository<T> : GenericRepository<T>, IApplicationRepository<T>
    where T : class
{
    public ApplicationRepository(ApplicationDbContext context) : base(context) { }
}
