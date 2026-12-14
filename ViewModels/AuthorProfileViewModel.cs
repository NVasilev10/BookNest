using BookNest.Models;

namespace BookNest.ViewModels;

public sealed class AuthorProfileViewModel
{
    public required Author Author { get; init; }
    public required IReadOnlyList<Book> Books { get; init; }
    public double AverageRating { get; init; }
    public int TotalReviews { get; init; }
    public int TotalComments { get; init; }
}
