using CinemaApp.Models;
using CinemaApp.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserService(UserManager<ApplicationUser> userManager) => _userManager = userManager;

    // La projection évite de charger les hachages de mots de passe.
    public async Task<IReadOnlyList<UserListItemVm>> GetAllAsync()
        => await _userManager.Users
            .OrderBy(u => u.Email)
            .Select(u => new UserListItemVm { Email = u.Email, City = u.City })
            .ToListAsync();
}
