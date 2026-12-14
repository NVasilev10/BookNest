using BookNest.Data;
using BookNest.Models;
using BookNest.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Services;

public class ReviewService : IReviewService
{
    private readonly ApplicationDbContext _context;

    public ReviewService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Review>> GetAllAsync()
    {
        return await _context.Reviews
            .Include(review => review.Book)
            .Include(review => review.User)
            .OrderByDescending(review => review.CreatedDate)
            .ToListAsync();
    }

    public async Task<List<MyRatingsViewModel>> GetUserRatingsAsync(string userId, string sortBy)
    {
        var reviews = await _context.Reviews.AsNoTracking()
            .Include(r => r.Book).ThenInclude(b => b.Author)
            .Include(r => r.Book).ThenInclude(b => b.Category)
            .Where(r => r.UserId == userId).ToListAsync();
        var bookIds = reviews.Select(r => r.BookId).Distinct().ToList();
        var aggregates = await _context.Reviews.Where(r => r.IsApproved && bookIds.Contains(r.BookId))
            .GroupBy(r => r.BookId)
            .Select(g => new { BookId = g.Key, Count = g.Count(), Average = g.Average(r => r.Rating) })
            .ToDictionaryAsync(g => g.BookId);

        var ratings = reviews.GroupBy(r => r.BookId).Select(group =>
        {
            var review = group.OrderByDescending(r => r.CreatedDate).First();
            aggregates.TryGetValue(group.Key, out var aggregate);
            return new MyRatingsViewModel
            {
                Book = review.Book,
                MyRating = review.Rating,
                MyComment = review.Comment,
                MyRatingDate = review.CreatedDate,
                AverageRating = aggregate?.Average ?? 0,
                TotalReviews = aggregate?.Count ?? 0
            };
        });
        return (sortBy switch
        {
            "oldest" => ratings.OrderBy(r => r.MyRatingDate),
            "highest" => ratings.OrderByDescending(r => r.MyRating),
            "lowest" => ratings.OrderBy(r => r.MyRating),
            _ => ratings.OrderByDescending(r => r.MyRatingDate)
        }).ToList();
    }

    public async Task<bool> CreateAsync(int bookId, string userId, Review review)
    {
        if (!await _context.Books.AnyAsync(book => book.Id == bookId))
        {
            return false;
        }

        review.BookId = bookId;
        review.UserId = userId;
        _context.Reviews.Add(review);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> SetApprovalAsync(int reviewId, bool isApproved)
    {
        var review = await _context.Reviews.FindAsync(reviewId);
        if (review == null)
        {
            return false;
        }

        review.IsApproved = isApproved;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int reviewId)
    {
        var review = await _context.Reviews.FindAsync(reviewId);
        if (review == null)
        {
            return false;
        }

        _context.Reviews.Remove(review);
        await _context.SaveChangesAsync();
        return true;
    }
}
