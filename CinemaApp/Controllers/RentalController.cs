using CinemaApp.Models;
using CinemaApp.Services;
using CinemaApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CinemaApp.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentalService;
    private readonly ICustomerService _customerService;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(
        IRentalService rentalService,
        ICustomerService customerService,
        UserManager<ApplicationUser> userManager)
    {
        _rentalService = rentalService;
        _customerService = customerService;
        _userManager = userManager;
    }

    // POST /Rental/Louer/5 : le client est toujours celui du compte connecté.
    [HttpPost("/Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var userId = _userManager.GetUserId(User);
        var user = userId is null ? null : await _userManager.FindByIdAsync(userId);
        if (user is null) return Challenge();

        // Crée le client ici si sa création a échoué à l'inscription (cf. Q8).
        var customerId = await _customerService.GetOrCreateForUserAsync(user);

        // Le service vérifie le film et sa disponibilité, puis écrit dans les deux bases.
        var (success, errorMessage) = await _rentalService.RentMovieAsync(movieId, customerId);
        if (!success)
            TempData["RentalError"] = errorMessage;

        return RedirectToAction(nameof(MesLocations));
    }

    // GET /Rental/MesLocations : le client vient du compte connecté, jamais de l'URL.
    public async Task<IActionResult> MesLocations()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        // CustomerId null : compte sans client (ex. un administrateur qui n'a jamais loué), donc sans location.
        var rentals = user.CustomerId is int customerId
            ? await _rentalService.GetRentalHistoryAsync(customerId)
            : new List<RentalHistoryItemVm>();
        return View(rentals);
    }

    // GET /Rental/Details/5 : 404 si la location n'existe pas ou appartient à un autre client (cf. Q11).
    public async Task<IActionResult> Details(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();
        if (user.CustomerId is not int customerId) return NotFound();

        var rental = await _rentalService.GetRentalDetailsAsync(id, customerId);
        return rental is null ? NotFound() : View(rental);
    }
}
