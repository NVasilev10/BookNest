using BookNest.Data;
using BookNest.Models;
using BookNest.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Services;

public sealed class ReadingProgressService : IReadingProgressService
{
    private readonly ApplicationDbContext _context;

    public ReadingProgressService(ApplicationDbContext context) => _context = context;

    public async Task<ReadingProgressResult> SaveAsync(int bookId, string userId, ReadingProgressInputModel input)
    {
        var book = await _context.Books.AsNoTracking().SingleOrDefaultAsync(b => b.Id == bookId);
        if (book == null)
            return ReadingProgressResult.BookNotFound;

        if (!Enum.IsDefined(input.Status))
            return ReadingProgressResult.InvalidStatus;
        var invalidPages = input.PagesRead < 0 || input.PagesRead > 10000 ||
            (book.TotalPages.HasValue && input.PagesRead > book.TotalPages.Value);
        var invalidDates = input.StartDate.HasValue && input.FinishDate.HasValue && input.FinishDate < input.StartDate;
        if (invalidPages && invalidDates)
            return ReadingProgressResult.InvalidPagesAndDates;
        if (invalidPages)
            return ReadingProgressResult.InvalidPages;
        if (invalidDates)
            return ReadingProgressResult.InvalidDates;

        var progress = await _context.BookReadingProgress.FindAsync(userId, bookId);
        if (progress == null)
        {
            progress = new BookReadingProgress { UserId = userId, BookId = bookId };
            _context.BookReadingProgress.Add(progress);
        }
        progress.Status = input.Status;
        progress.PagesRead = input.PagesRead;
        progress.StartDate = input.StartDate;
        progress.FinishDate = input.FinishDate;
        await _context.SaveChangesAsync();
        return ReadingProgressResult.Saved;
    }
}
