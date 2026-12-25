using CinemaApp.Models;
using CinemaApp.ViewModels;

namespace CinemaApp.Services;

public interface IRentalService
{
    Task<(bool Success, string? ErrorMessage)> RentMovieAsync(int movieId, int customerId);
    Task<IReadOnlyList<Rental>> GetLastRentalsAsync(int customerId, int n);
    Task<IReadOnlyList<Movie>> GetMostRentedMoviesAsync(int top);
    Task<IReadOnlyList<Movie>> GetNeverRentedMoviesAsync();
    Task<double> GetAverageRentalsPerCustomerAsync();

    /// <summary>Titre du film et date de chaque location du client, de la plus récente à la plus ancienne.</summary>
    Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);

    /// <summary>
    /// Détail d'une location, uniquement si elle appartient à ce client (cf. Q11).
    /// Null si elle n'existe pas ou appartient à un autre : l'appelant ne peut pas distinguer les deux cas.
    /// </summary>
    Task<RentalHistoryItemVm?> GetRentalDetailsAsync(int rentalId, int customerId);
}
