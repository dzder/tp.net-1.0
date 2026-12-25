using System.ComponentModel.DataAnnotations;

namespace CinemaApp.ViewModels;

public class ReviewFormViewModel
{
    public int MovieId { get; set; }
    public string MovieName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le nom est requis")]
    [StringLength(100)]
    public string Author { get; set; } = string.Empty;

    [Range(1, 5, ErrorMessage = "La note doit être entre 1 et 5")]
    public int Rating { get; set; } = 3;

    [StringLength(2000)]
    public string? Comment { get; set; }

    public string? TagsRaw { get; set; }
}
