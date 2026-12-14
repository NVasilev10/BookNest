using BookNest.Models;
using BookNest.ViewModels;

namespace BookNest.Services;

public interface IBookCatalogService
{
    IQueryable<Book> Search(string? searchString, int? authorId, int? categoryId, bool favoritesOnly, string? sortBy, string? userId);
    Task<BookIndexViewModel> GetPageAsync(string? searchString, int? authorId, int? categoryId, bool favoritesOnly, string? sortBy, int pageNumber, int pageSize, string? userId);
    Task<AuthorProfileViewModel?> GetAuthorProfileAsync(int id);
    Task<Book?> GetBookAsync(int id, bool includeCatalogData = false);
    Task CreateBookAsync(Book book);
    Task<bool> UpdateBookAsync(Book book);
    Task DeleteBookAsync(int id);
    Task<bool> ToggleFavoriteAsync(int bookId, string userId);
}
