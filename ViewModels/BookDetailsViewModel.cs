using BookNest.Models;

namespace BookNest.ViewModels;

public sealed class BookDetailsViewModel
{
    public Book Book { get; init; } = null!;
    public double AverageRating { get; init; }
    public int ReviewCount { get; init; }
    public bool IsFavorite { get; init; }
    public BookReadingProgress? ReadingProgress { get; init; }
    public IReadOnlyList<BookCollection> Collections { get; init; } = Array.Empty<BookCollection>();
}
