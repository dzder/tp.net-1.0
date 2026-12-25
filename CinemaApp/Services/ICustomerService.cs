using CinemaApp.Models;

namespace CinemaApp.Services;

public interface ICustomerService
{
    /// <summary>Tous les clients avec leur abonnement, triés par nom.</summary>
    Task<IReadOnlyList<Customer>> GetAllWithMembershipAsync();
    Task<IReadOnlyList<MembershipType>> GetMembershipTypesAsync();
    Task CreateAsync(Customer customer);

    /// <summary>
    /// Id du client lié au compte ; le client est créé s'il n'existe pas encore.
    /// Idempotent : peut être rappelé après un échec sans créer de doublon (cf. Q8).
    /// </summary>
    Task<int> GetOrCreateForUserAsync(ApplicationUser user);
}
