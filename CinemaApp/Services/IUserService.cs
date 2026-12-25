using CinemaApp.ViewModels;

namespace CinemaApp.Services;

public interface IUserService
{
    /// <summary>Tous les comptes (e-mail et ville), triés par e-mail.</summary>
    Task<IReadOnlyList<UserListItemVm>> GetAllAsync();
}
