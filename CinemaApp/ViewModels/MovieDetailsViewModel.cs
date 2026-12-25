using CinemaApp.Models;

namespace CinemaApp.ViewModels;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = null!;
    public List<MovieReview> Reviews { get; set; } = new();
    public double AverageRating { get; set; }
}
