using System.Globalization;
using System.Text;
using System.Text.Json;
using BookNest.Data;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Services;

public sealed class BookExportService : IBookExportService
{
    private readonly ApplicationDbContext _context;
    private readonly IBookCatalogService _catalog;

    public BookExportService(ApplicationDbContext context, IBookCatalogService catalog)
    {
        _context = context;
        _catalog = catalog;
    }

    public async Task<string> ExportCsvAsync(string? search, int? authorId, int? categoryId, bool favoritesOnly, string? sortBy, string? userId)
    {
        var books = await GetBooksAsync(search, authorId, categoryId, favoritesOnly, sortBy, userId);
        var csv = new StringBuilder();
        csv.AppendLine("Title,Author,Category,Published Year,Is Favorite,Average Rating");
        foreach (var book in books)
        {
            csv.AppendLine($"{EscapeCsv(book.Title)},{EscapeCsv(book.Author)},{EscapeCsv(book.Category)},{book.PublishedYear},{book.IsFavorite},{book.AverageRating.ToString(CultureInfo.InvariantCulture)}");
        }
        return csv.ToString();
    }

    public async Task<string> ExportJsonAsync(string? search, int? authorId, int? categoryId, bool favoritesOnly, string? sortBy, string? userId)
    {
        var books = await GetBooksAsync(search, authorId, categoryId, favoritesOnly, sortBy, userId);
        var export = books.Select(b => new { b.Id, b.Title, b.Author, b.Category, b.PublishedYear, b.IsFavorite, AverageRating = Math.Round(b.AverageRating, 2), b.ReviewCount });
        return JsonSerializer.Serialize(export, new JsonSerializerOptions { WriteIndented = true });
    }

    private async Task<List<ExportBook>> GetBooksAsync(string? search, int? authorId, int? categoryId, bool favoritesOnly, string? sortBy, string? userId)
    {
        var books = await _catalog.Search(search, authorId, categoryId, favoritesOnly, sortBy, userId).ToListAsync();
        var favorites = (await _context.BookFavorites.Where(f => f.UserId == userId).Select(f => f.BookId).ToListAsync()).ToHashSet();
        return books.Select(b => new ExportBook
        {
            Id = b.Id,
            Title = b.Title,
            Author = b.Author?.Name ?? "N/A",
            Category = b.Category?.Name ?? "N/A",
            PublishedYear = b.PublishedYear,
            IsFavorite = favorites.Contains(b.Id),
            AverageRating = b.Reviews.Any() ? b.Reviews.Average(r => r.Rating) : 0,
            ReviewCount = b.Reviews.Count
        }).ToList();
    }

    // Values starting with these characters are interpreted as formulas by spreadsheet apps (CSV injection).
    private static readonly char[] FormulaPrefixes = { '=', '+', '-', '@', '\t', '\r' };

    private static string EscapeCsv(string value)
    {
        if (value.Length > 0 && FormulaPrefixes.Contains(value[0]))
            value = "'" + value;
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private sealed class ExportBook
    {
        public int Id { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Author { get; init; } = string.Empty;
        public string Category { get; init; } = string.Empty;
        public int? PublishedYear { get; init; }
        public bool IsFavorite { get; init; }
        public double AverageRating { get; init; }
        public int ReviewCount { get; init; }
    }
}
