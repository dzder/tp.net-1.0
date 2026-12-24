using CinemaApp.Models;

namespace CinemaApp.Services;

public interface ICustomerService
{
    /// <summary>Tous les clients avec leur abonnement, triés par nom.</summary>
    Task<IReadOnlyList<Customer>> GetAllWithMembershipAsync();
    Task<IReadOnlyList<MembershipType>> GetMembershipTypesAsync();
    Task CreateAsync(Customer customer);
}
