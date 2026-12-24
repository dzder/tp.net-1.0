using CinemaApp.Data;

namespace CinemaApp.Repositories;

public class RentalRepository<T> : GenericRepository<T>, IRentalRepository<T>
    where T : class
{
    public RentalRepository(RentalDbContext context) : base(context) { }
}
