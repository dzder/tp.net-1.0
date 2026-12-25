using CinemaApp.Models;
using Microsoft.AspNetCore.Identity;

namespace CinemaApp.Data;

// Crée au démarrage les rôles et le compte administrateur s'ils sont absents.
public static class IdentitySeeder
{
    public const string AdminRole = "Admin";
    public const string CustomerRole = "Customer";
    public const string AdminPasswordVariable = "CINEMA_ADMIN_PASSWORD";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { AdminRole, CustomerRole })
        {
            if (!await roleManager.RoleExistsAsync(role))
                EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole(role)), $"création du rôle {role}");
        }

        var email = configuration["Admin:Email"]
            ?? throw new InvalidOperationException("Admin:Email est absent de la configuration.");

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            // Pas de promotion automatique : n'importe qui a pu s'inscrire avec cet email.
            if (!await userManager.IsInRoleAsync(existing, AdminRole))
                logger.LogWarning("Le compte {Email} existe mais n'a pas le rôle {Role}.", email, AdminRole);
            return;
        }

        var password = Environment.GetEnvironmentVariable(AdminPasswordVariable);
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "Compte administrateur non créé : la variable d'environnement {Variable} n'est pas définie.",
                AdminPasswordVariable);
            return;
        }

        var admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
        EnsureSucceeded(await userManager.CreateAsync(admin, password), "création de l'administrateur");
        EnsureSucceeded(await userManager.AddToRoleAsync(admin, AdminRole), "attribution du rôle Admin");
        logger.LogInformation("Compte administrateur {Email} créé.", email);
    }

    private static void EnsureSucceeded(IdentityResult result, string operation)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Échec du seed Identity ({operation}) : {string.Join(" ", result.Errors.Select(e => e.Description))}");
    }
}
