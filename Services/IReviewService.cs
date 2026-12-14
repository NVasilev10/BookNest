using BookNest.Models;
using BookNest.ViewModels;

namespace BookNest.Services;

public interface IReviewService
{
    Task<IReadOnlyList<Review>> GetAllAsync();
    Task<List<MyRatingsViewModel>> GetUserRatingsAsync(string userId, string sortBy);
    Task<bool> CreateAsync(int bookId, string userId, Review review);
    Task<bool> SetApprovalAsync(int reviewId, bool isApproved);
    Task<bool> DeleteAsync(int reviewId);
}
