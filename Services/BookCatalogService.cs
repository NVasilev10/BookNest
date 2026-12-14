using BookNest.Data;
using BookNest.Models;
using BookNest.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Services;

public class BookCatalogService : IBookCatalogService
{
    private readonly ApplicationDbContext _context;

    public BookCatalogService(ApplicationDbContext context)
    {
        _context = context;
    }

    public IQueryable<Book> Search(string? searchString, int? authorId, int? categoryId, bool favoritesOnly, string? sortBy, string? userId)
    {
        var books = _context.Books.AsNoTracking()
            .Include(b => b.Author)
            .Include(b => b.Category)
            .Include(b => b.Reviews.Where(r => r.IsApproved))
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            var search = searchString.ToLower();
            books = books.Where(b => b.Title.ToLower().Contains(search)
                || (b.Description != null && b.Description.ToLower().Contains(search))
                || b.Author.Name.ToLower().Contains(search));
        }

        if (authorId.HasValue)
            books = books.Where(b => b.AuthorId == authorId.Value);
        if (categoryId.HasValue)
            books = books.Where(b => b.CategoryId == categoryId.Value);
        if (favoritesOnly)
            books = books.Where(b => _context.BookFavorites.Any(f => f.UserId == userId && f.BookId == b.Id));

        return sortBy?.ToLower() switch
        {
            "rating_high" => books.OrderByDescending(b => b.Reviews.Where(r => r.IsApproved).Select(r => (double?)r.Rating).Average() ?? 0).ThenBy(b => b.Id),
            "rating_low" => books.OrderBy(b => b.Reviews.Where(r => r.IsApproved).Select(r => (double?)r.Rating).Average() ?? 0).ThenBy(b => b.Id),
            "newest" => books.OrderByDescending(b => b.PublishedYear).ThenBy(b => b.Id),
            "oldest" => books.OrderBy(b => b.PublishedYear).ThenBy(b => b.Id),
            _ => books.OrderBy(b => b.Title).ThenBy(b => b.Id)
        };
    }

    public async Task<BookIndexViewModel> GetPageAsync(string? searchString, int? authorId, int? categoryId, bool favoritesOnly, string? sortBy, int pageNumber, int pageSize, string? userId)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = Search(searchString, authorId, categoryId, favoritesOnly, sortBy, userId);
        var count = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(count / (double)pageSize);
        pageNumber = Math.Clamp(pageNumber, 1, Math.Max(totalPages, 1));
        var books = await query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
        var bookIds = books.Select(b => b.Id).ToList();
        var favoriteIds = (await _context.BookFavorites.Where(f => f.UserId == userId).Select(f => f.BookId).ToListAsync()).ToHashSet();
        var progress = await _context.BookReadingProgress.AsNoTracking()
            .Where(p => p.UserId == userId && bookIds.Contains(p.BookId)).ToDictionaryAsync(p => p.BookId);
        var authors = await _context.Authors.AsNoTracking().ToListAsync();
        var categories = await _context.Categories.AsNoTracking().ToListAsync();

        return new BookIndexViewModel
        {
            Books = books,
            FavoriteBookIds = favoriteIds,
            ReadingProgress = progress,
            Authors = new SelectList(authors, "Id", "Name", authorId),
            Categories = new SelectList(categories, "Id", "Name", categoryId),
            SearchString = searchString,
            AuthorId = authorId,
            CategoryId = categoryId,
            FavoritesOnly = favoritesOnly,
            SortBy = sortBy ?? "title",
            ResultCount = count,
            PageNumber = pageNumber,
            TotalPages = totalPages,
            PageSize = pageSize
        };
    }

    public async Task<AuthorProfileViewModel?> GetAuthorProfileAsync(int id)
    {
        var author = await _context.Authors.AsNoTracking()
            .Include(a => a.Books).ThenInclude(b => b.Reviews.Where(r => r.IsApproved))
            .FirstOrDefaultAsync(a => a.Id == id);
        if (author == null)
            return null;
        var books = author.Books.ToList();
        var reviews = books.SelectMany(b => b.Reviews).ToList();
        return new AuthorProfileViewModel
        {
            Author = author,
            Books = books,
            AverageRating = reviews.Count == 0 ? 0 : reviews.Average(r => r.Rating),
            TotalReviews = reviews.Count,
            TotalComments = reviews.Count(r => !string.IsNullOrEmpty(r.Comment))
        };
    }

    public async Task<BookDetailsViewModel?> GetBookDetailsAsync(int id, string? userId)
    {
        var book = await _context.Books.AsNoTracking()
            .Include(b => b.Author)
            .Include(b => b.Category)
            .Include(b => b.Reviews.Where(r => r.IsApproved).OrderByDescending(r => r.CreatedDate))
            .FirstOrDefaultAsync(b => b.Id == id);
        if (book == null)
            return null;

        var reviews = book.Reviews.ToList();
        var collections = userId == null
            ? Array.Empty<BookCollection>()
            : (await _context.BookCollections.AsNoTracking().Include(c => c.Books)
                .Where(c => c.UserId == userId).ToListAsync()).ToArray();
        var progress = userId == null ? null : await _context.BookReadingProgress.AsNoTracking()
            .SingleOrDefaultAsync(p => p.UserId == userId && p.BookId == id);
        var isFavorite = userId != null && await _context.BookFavorites
            .AnyAsync(f => f.UserId == userId && f.BookId == id);

        return new BookDetailsViewModel
        {
            Book = book,
            AverageRating = reviews.Count == 0 ? 0 : reviews.Average(r => r.Rating),
            ReviewCount = reviews.Count,
            IsFavorite = isFavorite,
            ReadingProgress = progress,
            Collections = collections
        };
    }

    public async Task<IReadOnlyList<Book>> GetFavoritesAsync(string userId)
    {
        return await _context.Books.AsNoTracking()
            .Include(b => b.Author)
            .Include(b => b.Category)
            .Where(b => _context.BookFavorites.Any(f => f.UserId == userId && f.BookId == b.Id))
            .OrderBy(b => b.Title)
            .ToListAsync();
    }

    public async Task<SelectList> GetAuthorOptionsAsync(int? selectedAuthorId = null)
    {
        var authors = await _context.Authors.AsNoTracking().ToListAsync();
        return new SelectList(authors, "Id", "Name", selectedAuthorId);
    }

    public async Task<SelectList> GetCategoryOptionsAsync(int? selectedCategoryId = null)
    {
        var categories = await _context.Categories.AsNoTracking().ToListAsync();
        return new SelectList(categories, "Id", "Name", selectedCategoryId);
    }

    public Task<bool> BookExistsAsync(int id) => _context.Books.AnyAsync(b => b.Id == id);

    public Task<Book?> GetBookAsync(int id, bool includeCatalogData = false)
    {
        var books = _context.Books.AsNoTracking().AsQueryable();
        if (includeCatalogData)
            books = books.Include(b => b.Author).Include(b => b.Category);
        return books.FirstOrDefaultAsync(b => b.Id == id);
    }

    public async Task CreateBookAsync(Book book)
    {
        _context.Books.Add(book);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateBookAsync(Book book)
    {
        var existing = await _context.Books.FindAsync(book.Id);
        if (existing == null)
            return false;
        existing.Title = book.Title;
        existing.Description = book.Description;
        existing.PublishedYear = book.PublishedYear;
        existing.ImageUrl = book.ImageUrl;
        existing.AuthorId = book.AuthorId;
        existing.CategoryId = book.CategoryId;
        existing.TotalPages = book.TotalPages;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task DeleteBookAsync(int id)
    {
        var book = await _context.Books.FindAsync(id);
        if (book != null)
        {
            _context.Books.Remove(book);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<bool> ToggleFavoriteAsync(int bookId, string userId)
    {
        if (!await _context.Books.AnyAsync(book => book.Id == bookId))
        {
            return false;
        }

        var favorite = await _context.BookFavorites.FindAsync(userId, bookId);
        if (favorite == null)
        {
            _context.BookFavorites.Add(new BookFavorite { UserId = userId, BookId = bookId });
        }
        else
        {
            _context.BookFavorites.Remove(favorite);
        }

        await _context.SaveChangesAsync();
        return true;
    }
}
