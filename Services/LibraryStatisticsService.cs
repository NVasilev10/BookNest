using BookNest.Data;
using BookNest.Models;
using BookNest.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Services;

public sealed class LibraryStatisticsService : ILibraryStatisticsService
{
    private readonly ApplicationDbContext _context;

    public LibraryStatisticsService(ApplicationDbContext context) => _context = context;

    public async Task<HomeViewModel> GetHomeAsync(string? userId)
    {
        var favorites = _context.BookFavorites.Where(f => f.UserId == userId).Select(f => f.BookId);
        var favoriteIds = (await favorites.ToListAsync()).ToHashSet();
        var progress = _context.BookReadingProgress.Where(p => p.UserId == userId);
        var cards = _context.Books.AsNoTracking().Select(b => new BookCardViewModel
        {
            Id = b.Id,
            Title = b.Title,
            ImageUrl = b.ImageUrl,
            AuthorName = b.Author.Name,
            CategoryName = b.Category.Name
        });

        return new HomeViewModel
        {
            BooksCount = await _context.Books.CountAsync(),
            FavoritesCount = favoriteIds.Count,
            AuthorsCount = await _context.Authors.CountAsync(),
            CategoriesCount = await _context.Categories.CountAsync(),
            BooksReading = await progress.CountAsync(p => p.Status == ReadingStatus.Reading),
            BooksFinished = await progress.CountAsync(p => p.Status == ReadingStatus.Finished),
            BooksWantToRead = await progress.CountAsync(p => p.Status == ReadingStatus.WantToRead),
            TotalPagesRead = await progress.SumAsync(p => p.PagesRead),
            FavoriteBookIds = favoriteIds,
            RecentBooks = await cards.OrderByDescending(b => b.Id).Take(6).ToListAsync(),
            FavoriteBooks = await cards.Where(b => favorites.Contains(b.Id)).Take(6).ToListAsync()
        };
    }

    public async Task<BookStatisticsViewModel> GetBookStatisticsAsync(string? userId)
    {
        var approvedReviews = _context.Reviews.Where(r => r.IsApproved);
        return new BookStatisticsViewModel
        {
            TotalBooks = await _context.Books.CountAsync(),
            TotalAuthors = await _context.Authors.CountAsync(),
            TotalCategories = await _context.Categories.CountAsync(),
            TotalFavorites = await _context.BookFavorites.CountAsync(f => f.UserId == userId),
            TotalReviews = await approvedReviews.CountAsync(),
            AverageRating = await approvedReviews.Select(r => (double?)r.Rating).AverageAsync() ?? 0,
            PopularAuthors = await _context.Authors.OrderByDescending(a => a.Books.Count).Take(5)
                .Select(a => new PopularCatalogItemViewModel { Name = a.Name, Description = a.Biography, BookCount = a.Books.Count }).ToListAsync(),
            PopularCategories = await _context.Categories.OrderByDescending(c => c.Books.Count).Take(5)
                .Select(c => new PopularCatalogItemViewModel { Name = c.Name, Description = c.Description, BookCount = c.Books.Count }).ToListAsync(),
            TopRatedBooks = await _context.Books.Where(b => b.Reviews.Any(r => r.IsApproved))
                .OrderByDescending(b => b.Reviews.Where(r => r.IsApproved).Average(r => r.Rating)).Take(5)
                .Select(b => new RatedBookViewModel
                {
                    Id = b.Id,
                    Title = b.Title,
                    AuthorName = b.Author.Name,
                    AverageRating = b.Reviews.Where(r => r.IsApproved).Average(r => r.Rating),
                    ReviewCount = b.Reviews.Count(r => r.IsApproved)
                }).ToListAsync()
        };
    }
}
