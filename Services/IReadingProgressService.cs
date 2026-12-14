using BookNest.ViewModels;

namespace BookNest.Services;

public enum ReadingProgressResult
{
    Saved,
    BookNotFound,
    InvalidPages,
    InvalidDates,
    InvalidPagesAndDates,
    InvalidStatus
}

public interface IReadingProgressService
{
    Task<ReadingProgressResult> SaveAsync(int bookId, string userId, ReadingProgressInputModel input);
}
