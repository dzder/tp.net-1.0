using CinemaApp.Models;
using CinemaApp.Repositories;

namespace CinemaApp.Services;

public class RentalService
{
    private readonly IUnitOfWork _catalog;        // ApplicationDbContext (CinemaDb)
    private readonly IRentalUnitOfWork _rental;   // RentalDbContext (CinemaRentalDb)

    public RentalService(IUnitOfWork catalog, IRentalUnitOfWork rental)
    {
        _catalog = catalog;
        _rental = rental;
    }

    public async Task<(bool Success, string? ErrorMessage)> RentMovieAsync(int movieId, int customerId)
    {
        var movie = await _catalog.Movies.GetByIdAsync(movieId);
        if (movie is null)
            return (false, "Film introuvable.");

        if (!movie.IsAvailable)
            return (false, "Ce film n'est plus disponible à la location.");

        var customer = await _rental.Customers.GetByIdAsync(customerId);
        if (customer is null)
            return (false, "Client introuvable.");

        // Deux bases distinctes => deux Unit of Work, aucune transaction commune.
        // On valide d'abord le catalogue, puis on compense si l'écriture de la location échoue.
        movie.IsAvailable = false;
        await _catalog.CompleteAsync();

        try
        {
            await _rental.Rentals.AddAsync(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rental.CompleteAsync();
            return (true, null);
        }
        catch (Exception ex)
        {
            // Compensation : restaurer la disponibilité si l'enregistrement de la location échoue
            movie.IsAvailable = true;
            await _catalog.CompleteAsync();
            return (false, $"Erreur lors de la location : {ex.Message}");
        }
    }
}
