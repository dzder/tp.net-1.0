using CinemaApp.Models;
using CinemaApp.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CinemaApp.Controllers;

public class CustomerController : Controller
{
    private readonly IRentalUnitOfWork _uow;

    public CustomerController(IRentalUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<IActionResult> Index()
    {
        var customers = await _uow.Customers.GetAllWithMembershipAsync();
        return View(customers);
    }

    public async Task<IActionResult> Create()
    {
        await LoadMembershipsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Customer c)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            await LoadMembershipsAsync();
            return View(c);
        }

        await _uow.Customers.AddAsync(c);
        await _uow.CompleteAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMembershipsAsync()
    {
        var memberships = await _uow.MembershipTypes.GetAllAsync();
        ViewBag.Memberships = memberships
            .OrderBy(m => m.Id)
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
    }
}
