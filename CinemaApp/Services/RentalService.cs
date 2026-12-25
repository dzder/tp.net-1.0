using CinemaApp.Models;
using CinemaApp.Repositories;
using CinemaApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CinemaApp.Services;

public class RentalService : IRentalService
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
        try
        {
            await _catalog.CompleteAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Le film a changé depuis sa lecture (RowVersion différent), en général loué par quelqu'un d'autre.
            // Pas de nouvel essai : aucune location n'est créée (cf. Q10).
            return (false, "Ce film vient d'être loué ou modifié par quelqu'un d'autre. Vérifiez sa disponibilité avant de réessayer.");
        }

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
            await _catalog.CompleteWithRetryAsync(() => movie.IsAvailable = true);
            return (false, $"Erreur lors de la location : {ex.Message}");
        }
    }
    public async Task<IReadOnlyList<Rental>> GetLastRentalsAsync(int customerId, int n){
        
        var customer = await _rental.Customers.GetByIdAsync(customerId);
        if (customer is null)
            return new List<Rental>();

        return await _rental.Rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(n)
            .ToListAsync();

        
    }
    public async Task<IReadOnlyList<Movie>> GetMostRentedMoviesAsync(int top)
    {
        // Requête 1 (RentalDbContext) : les ids des films les plus loués, déjà triés.
        var topIds = await _rental.Rentals.Query()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.MovieId)
            .Take(top)
            .Select(x => x.MovieId)
            .ToListAsync();

        // Requête 2 (ApplicationDbContext) : tous ces films en une fois (WHERE Id IN ...).
        var movies = await _catalog.Movies.Query()
            .Where(m => topIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id);

        // Le IN ne garantit aucun ordre : on reprend celui de topIds.
        return topIds
            .Where(movies.ContainsKey)
            .Select(id => movies[id])
            .ToList();
    }

    public async Task<IReadOnlyList<Movie>> GetNeverRentedMoviesAsync(){
        var rentedMovieIds = await _rental.Rentals.Query().Select(r => r.MovieId).Distinct().ToListAsync();
        return await _catalog.Movies.Query().Where(m => !rentedMovieIds.Contains(m.Id)).ToListAsync();
    }
    public async Task<double> GetAverageRentalsPerCustomerAsync(){
        var totalRentals = await _rental.Rentals.Query().CountAsync();
        var totalCustomers = await _rental.Customers.Query().CountAsync();
        return totalCustomers > 0 ? (double)totalRentals / totalCustomers : 0;
    }

    // Rental et Movie sont dans deux DbContext : jointure en mémoire, 2 requêtes au total (pas de N+1).
    public async Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        // Requête 1 (RentalDbContext) : les locations du client.
        var rentals = await _rental.Rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        if (rentals.Count == 0)
            return new List<RentalHistoryItemVm>();

        // Requête 2 (ApplicationDbContext) : tous les films concernés en une fois (WHERE Id IN ...).
        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        var movieNames = await _catalog.Movies.Query()
            .Where(m => movieIds.Contains(m.Id))
            .Select(m => new { m.Id, m.Name })
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        // Assemblage en mémoire. Aucune clé étrangère entre les deux bases :
        // le film peut avoir été supprimé du catalogue.
        return rentals
            .Select(r => new RentalHistoryItemVm
            {
                RentalId = r.Id,
                MovieId = r.MovieId,
                MovieName = movieNames.GetValueOrDefault(r.MovieId, "Film supprimé"),
                RentedAt = r.RentedAt
            })
            .ToList();
    }

    public async Task<RentalHistoryItemVm?> GetRentalDetailsAsync(int rentalId, int customerId)
    {
        // Le propriétaire fait partie du filtre : connaître l'id d'une location ne suffit pas pour la lire.
        var rental = await _rental.Rentals.Query()
            .Where(r => r.Id == rentalId)
            .Where(r => r.CustomerId == customerId)
            .FirstOrDefaultAsync();
        if (rental is null) return null;

        var movie = await _catalog.Movies.GetByIdAsync(rental.MovieId);
        return new RentalHistoryItemVm
        {
            RentalId = rental.Id,
            MovieId = rental.MovieId,
            MovieName = movie?.Name ?? "Film supprimé",
            RentedAt = rental.RentedAt
        };
    }
}
