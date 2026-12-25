using Microsoft.AspNetCore.Authorization;

namespace CinemaApp.Controllers;

/// <summary>[Authorize(Roles = "A,B")] à partir des constantes d'IdentitySeeder : un seul des rôles suffit.</summary>
public sealed class RoleAuthorizeAttribute : AuthorizeAttribute
{
    public RoleAuthorizeAttribute(params string[] roles) => Roles = string.Join(",", roles);
}
