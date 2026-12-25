using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CinemaApp.Controllers;

[RoleAuthorize(IdentitySeeder.AdminRole)]
public class CustomerController : Controller
{
    private readonly ICustomerService _customerService;

    public CustomerController(ICustomerService customerService)
    {
        _customerService = customerService;
    }

    public async Task<IActionResult> Index()
    {
        var customers = await _customerService.GetAllWithMembershipAsync();
        return View(customers);
    }

    public async Task<IActionResult> Create()
    {
        await LoadMembershipsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer c)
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

        await _customerService.CreateAsync(c);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMembershipsAsync()
    {
        var memberships = await _customerService.GetMembershipTypesAsync();
        ViewBag.Memberships = memberships
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
    }
}
