using CinemaApp.Models;
using CinemaApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public class CustomerService : ICustomerService
{
    private readonly IRentalUnitOfWork _rental;   // RentalDbContext (CinemaRentalDb)

    public CustomerService(IRentalUnitOfWork rental)
    {
        _rental = rental;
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
}
