using BookNest.Data;
using BookNest.Models;
using BookNest.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Services;

public sealed class ProfileService : IProfileService
{
    private const int RecentReviewCount = 5;

    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProfileService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<ProfileViewModel?> GetProfileAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return null;

        var progress = await _context.BookReadingProgress.AsNoTracking()
            .Where(p => p.UserId == userId)
            .Select(p => new { p.Status, p.PagesRead, p.BookId, p.Book.Title, p.Book.TotalPages })
            .ToListAsync();
        var reviews = _context.Reviews.AsNoTracking().Where(r => r.UserId == userId);

        return new ProfileViewModel
        {
            UserName = user.UserName ?? string.Empty,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            MemberSince = user.CreatedAt,
            Roles = (await _userManager.GetRolesAsync(user)).OrderBy(role => role).ToList(),
            FavoritesCount = await _context.BookFavorites.CountAsync(f => f.UserId == userId),
            ReviewsCount = await reviews.CountAsync(),
            AverageGivenRating = await reviews.Select(r => (double?)r.Rating).AverageAsync() ?? 0,
            CollectionsCount = await _context.BookCollections.CountAsync(c => c.UserId == userId),
            WantToReadCount = progress.Count(p => p.Status == ReadingStatus.WantToRead),
            ReadingCount = progress.Count(p => p.Status == ReadingStatus.Reading),
            FinishedCount = progress.Count(p => p.Status == ReadingStatus.Finished),
            TotalPagesRead = progress.Sum(p => p.PagesRead),
            CurrentlyReading = progress
                .Where(p => p.Status == ReadingStatus.Reading)
                .OrderBy(p => p.Title)
                .Select(p => new ProfileReadingItemViewModel { BookId = p.BookId, Title = p.Title, PagesRead = p.PagesRead, TotalPages = p.TotalPages })
                .ToList(),
            // The user's own reviews are listed even when hidden by a moderator, with their status shown.
            RecentReviews = await reviews
                .OrderByDescending(r => r.CreatedDate)
                .Take(RecentReviewCount)
                .Select(r => new ProfileReviewItemViewModel
                {
                    BookId = r.BookId,
                    BookTitle = r.Book.Title,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    CreatedDate = r.CreatedDate,
                    IsApproved = r.IsApproved
                })
                .ToListAsync()
        };
    }

    public async Task<EditProfileViewModel?> GetEditModelAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        return user == null ? null : new EditProfileViewModel
        {
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName
        };
    }

    public async Task<ProfileUpdateResult> UpdateProfileAsync(string userId, EditProfileViewModel model)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return ProfileUpdateResult.Failure("Потребителят не е намерен.");

        var emailOwner = await _userManager.FindByEmailAsync(model.Email);
        if (emailOwner != null && emailOwner.Id != user.Id)
            return ProfileUpdateResult.Failure("Този имейл вече се използва от друг акаунт.");

        user.FirstName = string.IsNullOrWhiteSpace(model.FirstName) ? null : model.FirstName.Trim();
        user.LastName = string.IsNullOrWhiteSpace(model.LastName) ? null : model.LastName.Trim();
        user.UpdatedAt = DateTime.UtcNow;

        if (!string.Equals(user.Email, model.Email, StringComparison.OrdinalIgnoreCase))
        {
            user.Email = model.Email;
            user.NormalizedEmail = _userManager.NormalizeEmail(model.Email);
            user.EmailConfirmed = false;
        }

        var result = await _userManager.UpdateAsync(user);
        return result.Succeeded
            ? ProfileUpdateResult.Success
            : new ProfileUpdateResult(false, result.Errors.Select(e => e.Description).ToList());
    }
}
