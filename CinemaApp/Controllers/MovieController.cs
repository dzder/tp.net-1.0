using CinemaApp.Models;
using CinemaApp.Services;
using CinemaApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CinemaApp.Controllers;

public class MovieController : Controller
{
    private readonly IMovieService _movieService;
    private readonly IGenreService _genreService;
    private readonly ICustomerService _customerService;
    private readonly IRentalService _rentalService;
    private readonly ReviewService _reviewService;

    public MovieController(
        IMovieService movieService,
        IGenreService genreService,
        ICustomerService customerService,
        IRentalService rentalService,
        ReviewService reviewService)
    {
        _movieService = movieService;
        _genreService = genreService;
        _customerService = customerService;
        _rentalService = rentalService;
        _reviewService = reviewService;
    }

    private async Task PopulateGenresDropDownAsync(int? selectedGenreId = null)
    {
        var genres = await _genreService.GetAllAsync();
        ViewBag.Genres = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), selectedGenreId);
    }

    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        var result = await _movieService.GetPagedAsync(sortOrder, page, pageSize);

        ViewData["CurrentSort"] = sortOrder;
        ViewData["NameSortParam"] = string.IsNullOrEmpty(sortOrder) ? "name_desc" : "";
        ViewData["GenreSortParam"] = sortOrder == "genre" ? "genre_desc" : "genre";
        ViewData["CurrentPage"] = result.Page;
        ViewData["TotalPages"] = Math.Max(1, result.TotalPages);
        ViewData["PageSize"] = result.PageSize;

        return View(result.Items);
    }

    // GET /Movie/SqlComparison?genreId=1&page=1&pageSize=1
    public async Task<IActionResult> SqlComparison(int genreId = 1, int page = 1, int pageSize = 1)
    {
        await PopulateGenresDropDownAsync(genreId);
        ViewData["CurrentPage"] = page;
        ViewData["PageSize"] = pageSize;
        return View(await _movieService.CompareAvailableByGenreSqlAsync(genreId, page, pageSize));
    }

    public async Task<IActionResult> Details(int id)
    {
        var movie = await _movieService.GetByIdAsync(id);
        if (movie is null) return NotFound();

        var customers = await _customerService.GetAllWithMembershipAsync();

        var vm = new MovieDetailsViewModel
        {
            Movie = movie,
            Reviews = await _reviewService.GetByMovieAsync(id),
            AverageRating = await _reviewService.GetAverageRatingAsync(id),
            Customers = customers
                .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
                .ToList()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int movieId, int customerId)
    {
        var (success, errorMessage) = await _rentalService.RentMovieAsync(movieId, customerId);
        if (!success)
        {
            TempData["RentalError"] = errorMessage;
        }
        return RedirectToAction(nameof(Details), new { id = movieId });
    }

    public async Task<IActionResult> Create()
    {
        await PopulateGenresDropDownAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        if (!ModelState.IsValid)
        {
            await PopulateGenresDropDownAsync(movie.GenreId);
            return View(movie);
        }

        await _movieService.CreateAsync(movie);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _movieService.GetByIdAsync(id);
        if (movie is null) return NotFound();

        await PopulateGenresDropDownAsync(movie.GenreId);
        return View(movie);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie movie)
    {
        if (id != movie.Id) return NotFound();

        if (!ModelState.IsValid)
        {
            await PopulateGenresDropDownAsync(movie.GenreId);
            return View(movie);
        }

        // Seuls les champs du formulaire sont modifiés : IsAvailable garde sa valeur en base.
        if (!await _movieService.UpdateAsync(id, movie.Name, movie.GenreId))
            return NotFound();

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _movieService.GetByIdAsync(id);
        if (movie is null) return NotFound();
        return View(movie);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _movieService.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }
}
