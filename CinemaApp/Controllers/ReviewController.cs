using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Controllers;

/// <summary>
/// Gère les avis clients stockés dans MongoDB.
/// Le catalogue (Movie) reste dans SQL Server via ApplicationDbContext.
/// </summary>
public class ReviewController : Controller
{
    private readonly ReviewService _reviewService;
    private readonly ApplicationDbContext _db;

    public ReviewController(ReviewService reviewService, ApplicationDbContext db)
    {
        _reviewService = reviewService;
        _db = db;
    }

    // GET /Review/ForMovie/5
    public async Task<IActionResult> ForMovie(int id)
    {
        var movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (movie is null) return NotFound();

        var reviews = await _reviewService.GetByMovieAsync(id);
        var avg = await _reviewService.GetAverageRatingAsync(id);

        ViewBag.Movie = movie;
        ViewBag.AverageRating = avg;
        return View(reviews);
    }

    // GET /Review/Add/5
    public async Task<IActionResult> Add(int id)
    {
        var movie = await _db.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null) return NotFound();

        return View(new ReviewFormViewModel
        {
            MovieId = id,
            MovieName = movie.Name
        });
    }

    // POST /Review/Add
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(ReviewFormViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var review = new MovieReview
        {
            MovieId  = vm.MovieId,
            Author   = vm.Author,
            Rating   = vm.Rating,
            Comment  = vm.Comment,
            Tags     = string.IsNullOrWhiteSpace(vm.TagsRaw)
                        ? new List<string>()
                        : vm.TagsRaw.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList(),
            CreatedAt = DateTime.UtcNow
        };

        await _reviewService.CreateAsync(review);
        return RedirectToAction(nameof(ForMovie), new { id = vm.MovieId });
    }

    // POST /Review/Delete
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, int movieId)
    {
        await _reviewService.DeleteAsync(id);
        return RedirectToAction(nameof(ForMovie), new { id = movieId });
    }
}
