using CinemaApp.Models;

namespace CinemaApp.Repositories;

public interface IReviewRepository
{
    Task<List<MovieReview>> GetByMovieAsync(int movieId);
    Task<double> GetAverageRatingAsync(int movieId);
    Task CreateAsync(MovieReview review);
    Task DeleteAsync(string id);
}
