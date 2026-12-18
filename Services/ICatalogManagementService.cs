using BookNest.Models;

namespace BookNest.Services;

public enum CatalogDeleteResult
{
    Deleted,
    NotFound,
    HasBooks
}

public interface ICatalogManagementService
{
    Task<List<Author>> SearchAuthorsAsync(string? search);
    Task<Author?> GetAuthorAsync(int id, bool includeBooks = false);
    Task CreateAuthorAsync(Author author);
    Task<bool> UpdateAuthorAsync(Author author);
    Task<CatalogDeleteResult> DeleteAuthorAsync(int? id);
    Task<List<Category>> SearchCategoriesAsync(string? search);
    Task<Category?> GetCategoryAsync(int id, bool includeBooks = false);
    Task CreateCategoryAsync(Category category);
    Task<bool> UpdateCategoryAsync(Category category);
    Task<CatalogDeleteResult> DeleteCategoryAsync(int? id);
}
