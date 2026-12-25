using CinemaApp.Data;
using CinemaApp.Models;
using CinemaApp.Services;
using CinemaApp.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CinemaApp.Controllers;


public class ReviewController : Controller
{
    private readonly ReviewService _reviewService;
    private readonly IMovieService _movieService;

    public ReviewController(ReviewService reviewService, IMovieService movieService)
    {
        _reviewService = reviewService;
        _movieService = movieService;
    }
    [RoleAuthorize(IdentitySeeder.CustomerRole, IdentitySeeder.AdminRole)]
    // GET /Review/ForMovie/5
    public async Task<IActionResult> ForMovie(int id)
    {
        var movie = await _movieService.GetByIdAsync(id);
        if (movie is null) return NotFound();

        var reviews = await _reviewService.GetByMovieAsync(id);
        var avg = await _reviewService.GetAverageRatingAsync(id);

        ViewBag.Movie = movie;
        ViewBag.AverageRating = avg;
        return View(reviews);
    }
    [RoleAuthorize(IdentitySeeder.CustomerRole, IdentitySeeder.AdminRole)]
    // GET /Review/Add/5
    public async Task<IActionResult> Add(int id)
    {
        var movie = await _movieService.GetByIdAsync(id);
        if (movie is null) return NotFound();

        return View(new ReviewFormViewModel
        {
            MovieId = id,
            MovieName = movie.Name
        });
    }

    // POST /Review/Add
    [RoleAuthorize(IdentitySeeder.CustomerRole, IdentitySeeder.AdminRole)]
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
    [RoleAuthorize(IdentitySeeder.CustomerRole, IdentitySeeder.AdminRole)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id, int movieId)
    {
        await _reviewService.DeleteAsync(id);
        return RedirectToAction(nameof(ForMovie), new { id = movieId });
    }
}
