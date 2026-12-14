using BookNest.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BookNest.ViewModels;

public sealed class BookIndexViewModel
{
    public List<Book> Books { get; init; } = new();
    public HashSet<int> FavoriteBookIds { get; init; } = new();
    public Dictionary<int, BookReadingProgress> ReadingProgress { get; init; } = new();
    public SelectList Authors { get; init; } = null!;
    public SelectList Categories { get; init; } = null!;
    public string? SearchString { get; init; }
    public int? AuthorId { get; init; }
    public int? CategoryId { get; init; }
    public bool FavoritesOnly { get; init; }
    public string SortBy { get; init; } = "title";
    public int ResultCount { get; init; }
    public int PageNumber { get; init; }
    public int TotalPages { get; init; }
    public int PageSize { get; init; }
}
