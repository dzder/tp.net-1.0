using CinemaApp.Models;
using CinemaApp.Repositories;

namespace CinemaApp.Services;

/// <summary>
/// Service applicatif pour les avis clients, s'appuyant sur IReviewRepository.
/// </summary>
public class ReviewService
{
    private readonly IReviewRepository _reviewRepository;

    public ReviewService(IReviewRepository reviewRepository)
    {
        _reviewRepository = reviewRepository;
    }

    // ── Lecture ──────────────────────────────────────────────────────────────

    public Task<List<MovieReview>> GetByMovieAsync(int movieId) =>
        _reviewRepository.GetByMovieAsync(movieId);

    public Task<double> GetAverageRatingAsync(int movieId) =>
        _reviewRepository.GetAverageRatingAsync(movieId);

    // ── Écriture ─────────────────────────────────────────────────────────────

    public Task CreateAsync(MovieReview review) =>
        _reviewRepository.CreateAsync(review);

    public Task DeleteAsync(string id) =>
        _reviewRepository.DeleteAsync(id);
}
