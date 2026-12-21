using CinemaApp.Data;
using CinemaApp.Models;

namespace CinemaApp.Repositories;

public class RentalUnitOfWork : IRentalUnitOfWork
{
    // Le RentalDbContext est créé et libéré par le conteneur DI (scoped) : on ne le dispose pas ici.
    private readonly RentalDbContext _context;

    public ICustomerRepository Customers { get; }
    public IRentalRepository<Rental> Rentals { get; }
    public IRentalRepository<MembershipType> MembershipTypes { get; }

    public RentalUnitOfWork(
        RentalDbContext context,
        ICustomerRepository customers,
        IRentalRepository<Rental> rentals,
        IRentalRepository<MembershipType> membershipTypes)
    {
        _context = context;
        Customers = customers;
        Rentals = rentals;
        MembershipTypes = membershipTypes;
    }

    public Task<int> CompleteAsync() => _context.SaveChangesAsync();
}
