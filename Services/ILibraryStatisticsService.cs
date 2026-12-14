using BookNest.ViewModels;

namespace BookNest.Services;

public interface ILibraryStatisticsService
{
    Task<HomeViewModel> GetHomeAsync(string? userId);
    Task<BookStatisticsViewModel> GetBookStatisticsAsync(string? userId);
}
