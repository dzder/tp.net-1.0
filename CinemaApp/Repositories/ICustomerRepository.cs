using CinemaApp.Models;

namespace CinemaApp.Repositories;

public interface ICustomerRepository : IRentalRepository<Customer>
{
    Task<IReadOnlyList<Customer>> GetAllWithMembershipAsync();
}
