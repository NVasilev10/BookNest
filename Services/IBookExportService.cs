namespace BookNest.Services;

public interface IBookExportService
{
    Task<string> ExportCsvAsync(string? search, int? authorId, int? categoryId, bool favoritesOnly, string? sortBy, string? userId);
    Task<string> ExportJsonAsync(string? search, int? authorId, int? categoryId, bool favoritesOnly, string? sortBy, string? userId);
}
