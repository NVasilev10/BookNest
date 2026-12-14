using BookNest.ViewModels;

namespace BookNest.Services;

public interface IAdminDashboardService
{
    Task<AdminDashboardViewModel> GetDashboardAsync();
}
