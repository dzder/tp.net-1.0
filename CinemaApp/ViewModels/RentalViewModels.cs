namespace CinemaApp.ViewModels;

/// <summary>Ligne de l'historique d'un client : Rental (RentalDbContext) + nom du film (ApplicationDbContext).</summary>
public class RentalHistoryItemVm
{
    public int RentalId { get; set; }
    public int MovieId { get; set; }
    public string MovieName { get; set; } = "";
    public DateTime RentedAt { get; set; }
}
