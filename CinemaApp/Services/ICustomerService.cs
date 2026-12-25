using CinemaApp.Models;

namespace CinemaApp.Services;

public interface ICustomerService
{
    /// <summary>Tous les clients avec leur abonnement, triés par nom.</summary>
    Task<IReadOnlyList<Customer>> GetAllWithMembershipAsync();
    Task<IReadOnlyList<MembershipType>> GetMembershipTypesAsync();
    Task CreateAsync(Customer customer);

    /// <summary>
    /// Id du client lié au compte. À défaut, rattache l'unique client sans compte ayant le même email, sinon en crée un.
    /// Idempotent : peut être rappelé après un échec sans créer de doublon (cf. Q8).
    /// </summary>
    Task<int> GetOrCreateForUserAsync(ApplicationUser user);
}
