using CinemaApp.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CinemaApp.ViewModels;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = null!;
    public List<MovieReview> Reviews { get; set; } = new();
    public double AverageRating { get; set; }

    /// <summary>Clients proposés à l'administrateur ; vide pour les autres utilisateurs.</summary>
    public List<SelectListItem> Customers { get; set; } = new();
}
