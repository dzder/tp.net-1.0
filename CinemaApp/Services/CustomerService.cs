using CinemaApp.Models;
using CinemaApp.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public class CustomerService : ICustomerService
{
    private const int StandardMembershipId = 1;

    private readonly IRentalUnitOfWork _rental;   // RentalDbContext (CinemaRentalDb)
    private readonly UserManager<ApplicationUser> _userManager;   // AppIdentityDbContext (CinemaIdentityDb)

    public CustomerService(IRentalUnitOfWork rental, UserManager<ApplicationUser> userManager)
    {
        _rental = rental;
        _userManager = userManager;
    }

    public Task<IReadOnlyList<Customer>> GetAllWithMembershipAsync()
        => _rental.Customers.GetAllWithMembershipAsync();

    public async Task<IReadOnlyList<MembershipType>> GetMembershipTypesAsync()
        => await _rental.MembershipTypes.Query()
            .OrderBy(m => m.Id)
            .ToListAsync();

    public async Task CreateAsync(Customer customer)
    {
        await _rental.Customers.AddAsync(customer);
        await _rental.CompleteAsync();
    }

    public async Task<int> GetOrCreateForUserAsync(ApplicationUser user)
    {
        if (user.CustomerId is int linkedId)
            return linkedId;

        // Le client peut déjà exister si un appel précédent a échoué avant d'enregistrer CustomerId.
        var customerId = await FindIdByUserAsync(user.Id)
            ?? await LinkByEmailAsync(user)
            ?? await CreateForUserAsync(user);

        // Si cette écriture échoue, rien n'est perdu : le prochain appel retrouvera le client par UserId.
        user.CustomerId = customerId;
        await _userManager.UpdateAsync(user);
        return customerId;
    }

    // Client ajouté par l'administrateur avant l'inscription : on le rattache au compte au lieu d'en créer un second.
    // Limite : l'email n'est pas confirmé (RequireConfirmedAccount = false), donc rien ne prouve qu'il appartient à l'inscrit.
    private async Task<int?> LinkByEmailAsync(ApplicationUser user)
    {
        if (string.IsNullOrWhiteSpace(user.Email)) return null;

        var matches = await _rental.Customers.Query()
            .Where(c => c.UserId == null && c.Email == user.Email)
            .Select(c => c.Id)
            .Take(2)
            .ToListAsync();
        // L'email n'est pas unique : si plusieurs clients correspondent, on ne choisit pas au hasard.
        if (matches.Count != 1) return null;

        var customer = await _rental.Customers.GetByIdAsync(matches[0]);
        if (customer is null) return null;

        customer.UserId = user.Id; // nom et abonnement choisis par l'administrateur : conservés
        await _rental.CompleteAsync();
        return customer.Id;
    }

    private async Task<int> CreateForUserAsync(ApplicationUser user)
    {
        var customer = new Customer
        {
            Name = user.FullName ?? "Client",
            Email = user.Email,
            UserId = user.Id,
            MembershipTypeId = StandardMembershipId
        };

        try
        {
            await CreateAsync(customer);
            return customer.Id;
        }
        catch (DbUpdateException)
        {
            // Une requête simultanée a pu créer le client : l'index unique refuse alors le doublon.
            _rental.Customers.Remove(customer); // jamais insérée : l'entité est simplement détachée du contexte
            if (await FindIdByUserAsync(user.Id) is int existingId)
                return existingId;
            throw;
        }
    }

    private Task<int?> FindIdByUserAsync(string userId)
        => _rental.Customers.Query()
            .Where(c => c.UserId == userId)
            .Select(c => (int?)c.Id)
            .FirstOrDefaultAsync();
}
