using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace CinemaApp.Controllers;

public class GenreController : Controller
{
    private readonly IGenreService _genreService;

    public GenreController(IGenreService genreService) => _genreService = genreService;

    public async Task<IActionResult> Index()
        => View(await _genreService.GetAllAsync());

    [RoleAuthorize(IdentitySeeder.AdminRole)]
    public IActionResult Create() => View();

    [RoleAuthorize(IdentitySeeder.AdminRole)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);

        await _genreService.CreateAsync(genre);
        return RedirectToAction(nameof(Index));
    }

    [RoleAuthorize(IdentitySeeder.AdminRole)]
    public async Task<IActionResult> Edit(int id)
    {
        var genre = await _genreService.GetByIdAsync(id);
        return genre is null ? NotFound() : View(genre);
    }

    [RoleAuthorize(IdentitySeeder.AdminRole)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name")] Genre genre)
    {
        if (id != genre.Id) return NotFound();
        if (!ModelState.IsValid) return View(genre);

        if (!await _genreService.UpdateAsync(id, genre.Name)) return NotFound();
        return RedirectToAction(nameof(Index));
    }

    [RoleAuthorize(IdentitySeeder.AdminRole)]
    public async Task<IActionResult> Delete(int id)
    {
        var genre = await _genreService.GetByIdAsync(id);
        return genre is null ? NotFound() : View(genre);
    }

    [RoleAuthorize(IdentitySeeder.AdminRole)]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var genre = await _genreService.GetByIdAsync(id);
        if (genre is null) return NotFound();

        if (!await _genreService.DeleteAsync(id))
        {
            ModelState.AddModelError(string.Empty, "Ce genre contient des films : il ne peut pas être supprimé.");
            return View(genre);
        }
        return RedirectToAction(nameof(Index));
    }
}
