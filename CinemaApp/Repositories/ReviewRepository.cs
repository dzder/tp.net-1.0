using CinemaApp.Data;
using CinemaApp.Models;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace CinemaApp.Repositories;


public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<MovieReview> _reviews;

    public ReviewRepository(IOptions<MongoDbSettings> settings)
    {
        var client = new MongoClient(settings.Value.ConnectionString);
        var database = client.GetDatabase(settings.Value.DatabaseName);
        _reviews = database.GetCollection<MovieReview>(settings.Value.ReviewsCollection);

        // Index sur movieId pour accélérer les lectures par film
        var indexModel = new CreateIndexModel<MovieReview>(
            Builders<MovieReview>.IndexKeys.Ascending(r => r.MovieId));
        _reviews.Indexes.CreateOne(indexModel);
    }

    public async Task<List<MovieReview>> GetByMovieAsync(int movieId) =>
        await _reviews
            .Find(r => r.MovieId == movieId)
            .SortByDescending(r => r.CreatedAt)
            .ToListAsync();

    public async Task<double> GetAverageRatingAsync(int movieId)
    {
        var reviews = await GetByMovieAsync(movieId);
        return reviews.Count == 0 ? 0 : reviews.Average(r => r.Rating);
    }

    public async Task CreateAsync(MovieReview review) =>
        await _reviews.InsertOneAsync(review);

    public async Task DeleteAsync(string id) =>
        await _reviews.DeleteOneAsync(r => r.Id == id);
}
