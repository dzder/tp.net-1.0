using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace CinemaApp.Models;

public class ApplicationUser : IdentityUser
{
    [StringLength(100)]
    public string? City { get; set; }

    // Référence logique vers Customer (RentalDbContext) : autre base, donc ni FK ni navigation.
    // Null pour un compte sans client (ex. l'administrateur).
    public int? CustomerId { get; set; }
}
