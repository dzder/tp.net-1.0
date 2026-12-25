using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace CinemaApp.Models;

public class ApplicationUser : IdentityUser
{
    // Conservé ici pour pouvoir créer le Customer plus tard si sa création échoue à l'inscription (cf. Q8).
    [StringLength(100)]
    public string? FullName { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    // Référence logique vers Customer (RentalDbContext) : autre base, donc ni FK ni navigation.
    // Null pour un compte sans client (ex. l'administrateur) ou dont le client n'est pas encore créé (cf. Q8).
    public int? CustomerId { get; set; }
}
