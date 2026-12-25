using CinemaApp.Data;
using CinemaApp.Models;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Repositories;

public class CustomerRepository : RentalRepository<Customer>, ICustomerRepository
{
    public CustomerRepository(RentalDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Customer>> GetAllWithMembershipAsync()
        => await _dbSet
            .AsNoTracking()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name)
            .ToListAsync();
}
