using CinemaApp.Data;
using CinemaApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace CinemaApp.Controllers;

[RoleAuthorize(IdentitySeeder.AdminRole)]
public class UserManagementController : Controller
{
    private readonly IUserService _userService;

    public UserManagementController(IUserService userService) => _userService = userService;

    public async Task<IActionResult> Index()
        => View(await _userService.GetAllAsync());
}
