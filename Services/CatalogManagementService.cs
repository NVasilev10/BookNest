using BookNest.Data;
using BookNest.Models;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Services;

public sealed class CatalogManagementService : ICatalogManagementService
{
    private readonly ApplicationDbContext _context;

    public CatalogManagementService(ApplicationDbContext context) => _context = context;

    public Task<List<Author>> SearchAuthorsAsync(string? search)
    {
        var authors = _context.Authors.AsNoTracking().Include(a => a.Books).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            authors = authors.Where(a => a.Name.Contains(search));
        return authors.ToListAsync();
    }

    public Task<Author?> GetAuthorAsync(int id, bool includeBooks = false)
    {
        var authors = _context.Authors.AsNoTracking().AsQueryable();
        if (includeBooks)
            authors = authors.Include(a => a.Books);
        return authors.FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task CreateAuthorAsync(Author author)
    {
        _context.Authors.Add(author);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateAuthorAsync(Author author)
    {
        var existing = await _context.Authors.FindAsync(author.Id);
        if (existing == null)
            return false;
        existing.Name = author.Name;
        existing.Biography = author.Biography;
        try
        {
            await _context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Authors.AnyAsync(a => a.Id == author.Id))
                return false;
            throw;
        }
    }

    public async Task DeleteAuthorAsync(int? id)
    {
        if (!id.HasValue)
            return;
        var author = await _context.Authors.FindAsync(id.Value);
        if (author != null)
        {
            _context.Authors.Remove(author);
            await _context.SaveChangesAsync();
        }
    }

    public Task<List<Category>> SearchCategoriesAsync(string? search)
    {
        var categories = _context.Categories.AsNoTracking().Include(c => c.Books).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            categories = categories.Where(c => c.Name.Contains(search));
        return categories.ToListAsync();
    }

    public Task<Category?> GetCategoryAsync(int id, bool includeBooks = false)
    {
        var categories = _context.Categories.AsNoTracking().AsQueryable();
        if (includeBooks)
            categories = categories.Include(c => c.Books);
        return categories.FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task CreateCategoryAsync(Category category)
    {
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateCategoryAsync(Category category)
    {
        var existing = await _context.Categories.FindAsync(category.Id);
        if (existing == null)
            return false;
        existing.Name = category.Name;
        existing.Description = category.Description;
        try
        {
            await _context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Categories.AnyAsync(c => c.Id == category.Id))
                return false;
            throw;
        }
    }

    public async Task DeleteCategoryAsync(int? id)
    {
        if (!id.HasValue)
            return;
        var category = await _context.Categories.FindAsync(id.Value);
        if (category != null)
        {
            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
        }
    }
}
