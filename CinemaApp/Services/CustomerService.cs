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
        var customerId = await FindIdByUserAsync(user.Id) ?? await CreateForUserAsync(user);

        // Si cette écriture échoue, rien n'est perdu : le prochain appel retrouvera le client par UserId.
        user.CustomerId = customerId;
        await _userManager.UpdateAsync(user);
        return customerId;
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
