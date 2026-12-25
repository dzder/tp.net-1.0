using CinemaApp.Models;

namespace CinemaApp.Repositories;

/// <summary>
/// Unit of Work du contexte de location (RentalDbContext).
/// Regroupe les repositories de ce contexte ; CompleteAsync() valide tout en un seul SaveChanges.
/// </summary>
public interface IRentalUnitOfWork
{
    ICustomerRepository Customers { get; }
    IRentalRepository<Rental> Rentals { get; }
    IRentalRepository<MembershipType> MembershipTypes { get; }
    Task<int> CompleteAsync();
}
