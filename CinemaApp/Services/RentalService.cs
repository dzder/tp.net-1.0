using CinemaApp.Data;
using CinemaApp.Models;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public class RentalService
{
    private readonly ApplicationDbContext _catalogDb;
    private readonly RentalDbContext _rentalDb;

    public RentalService(ApplicationDbContext catalogDb, RentalDbContext rentalDb)
    {
        _catalogDb = catalogDb;
        _rentalDb = rentalDb;
    }

    public async Task<(bool Success, string? ErrorMessage)> RentMovieAsync(int movieId, int customerId)
    {
        var movie = await _catalogDb.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
        if (movie is null)
            return (false, "Film introuvable.");

        if (!movie.IsAvailable)
            return (false, "Ce film n'est plus disponible à la location.");

        var customerExists = await _rentalDb.Customers.AnyAsync(c => c.Id == customerId);
        if (!customerExists)
            return (false, "Client introuvable.");

        movie.IsAvailable = false;
        await _catalogDb.SaveChangesAsync();

        try
        {
            _rentalDb.Rentals.Add(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rentalDb.SaveChangesAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            // Compensation : restaurer la disponibilité si l'enregistrement de la location échoue
            movie.IsAvailable = true;
            await _catalogDb.SaveChangesAsync();
            return (false, $"Erreur lors de la location : {ex.Message}");
        }
    }
}
