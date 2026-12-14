using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using BookNest.ViewModels;

namespace BookNest.Controllers
{
    public partial class BooksController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IBookCatalogService _bookCatalogService;
        private readonly IBookCollectionService _bookCollectionService;
        private readonly IReviewService _reviewService;
        private readonly ILibraryStatisticsService _statistics;
        private readonly IBookExportService _export;
        private readonly IReadingProgressService _readingProgress;

        public BooksController(
            ApplicationDbContext context,
            IBookCatalogService bookCatalogService,
            IBookCollectionService bookCollectionService,
            IReviewService reviewService,
            ILibraryStatisticsService statistics,
            IBookExportService export,
            IReadingProgressService readingProgress)
        {
            _context = context;
            _bookCatalogService = bookCatalogService;
            _bookCollectionService = bookCollectionService;
            _reviewService = reviewService;
            _statistics = statistics;
            _export = export;
            _readingProgress = readingProgress;
        }

        // GET: Books
        public async Task<IActionResult> Index(
            string? searchString,
            int? authorId,
            int? categoryId,
            bool favoritesOnly = false,
            string sortBy = "title",
            int pageNumber = 1,
            int pageSize = 6)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var model = await _bookCatalogService.GetPageAsync(searchString, authorId, categoryId, favoritesOnly, sortBy, pageNumber, pageSize, userId);
            return View(model);
        }

        // GET: Books/Favorites
        [Authorize]
        public async Task<IActionResult> Favorites()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var favoriteBooks = await _context.Books
                .Include(b => b.Author)
                .Include(b => b.Category)
                .Where(b => _context.BookFavorites.Any(f => f.UserId == userId && f.BookId == b.Id))
                .OrderBy(b => b.Title)
                .ToListAsync();

            ViewData["FavoritesCount"] = favoriteBooks.Count;
            return View(favoriteBooks);
        }

        // GET: Books/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Books
                .AsNoTracking()
                .Include(b => b.Author)
                .Include(b => b.Category)
                .Include(b => b.Reviews.Where(r => r.IsApproved).OrderByDescending(r => r.CreatedDate))
                .FirstOrDefaultAsync(m => m.Id == id);

            if (book == null)
            {
                return NotFound();
            }

            // Calculate average rating
            var averageRating = book.Reviews.Any() 
                ? book.Reviews.Average(r => r.Rating) 
                : 0;
            ViewData["AverageRating"] = averageRating;
            ViewData["ReviewCount"] = book.Reviews.Count;

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var collections = userId == null
                ? new List<BookCollection>()
                : await _bookCollectionService.GetForUserAsync(userId);
            ViewData["Collections"] = collections;
            ViewData["IsFavorite"] = userId != null && await _context.BookFavorites.AnyAsync(f => f.UserId == userId && f.BookId == book.Id);
            ViewData["ReadingProgress"] = userId == null ? null : await _context.BookReadingProgress.AsNoTracking()
                .SingleOrDefaultAsync(p => p.UserId == userId && p.BookId == book.Id);

            return View(book);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateReadingProgress(int id, ReadingProgressInputModel input)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return Challenge();
            if (ModelState.IsValid)
            {
                var result = await _readingProgress.SaveAsync(id, userId, input);
                if (result == ReadingProgressResult.BookNotFound)
                    return NotFound();
                if (result == ReadingProgressResult.InvalidPages || result == ReadingProgressResult.InvalidPagesAndDates)
                    ModelState.AddModelError(nameof(input.PagesRead), "Pages read must be valid and cannot exceed the book's total pages.");
                if (result == ReadingProgressResult.InvalidDates || result == ReadingProgressResult.InvalidPagesAndDates)
                    ModelState.AddModelError(nameof(input.FinishDate), "The finish date cannot be before the start date.");
                if (result == ReadingProgressResult.InvalidStatus)
                    ModelState.AddModelError(nameof(input.Status), "Invalid reading status.");
            }

            if (!ModelState.IsValid)
                TempData["ProgressError"] = "Check the status, page count and dates. Pages read cannot exceed total pages, and the finish date cannot precede the start date.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Books/Create
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create()
        {
            await PopulateDropdowns();
            return View();
        }

        private async Task PopulateDropdowns(int selectedAuthorId = 0, int selectedCategoryId = 0)
        {
            var authors = await _context.Authors.ToListAsync();
            var categories = await _context.Categories.ToListAsync();

            if (!authors.Any())
            {
                ModelState.AddModelError("", "No authors available. Please add an author first.");
            }
            if (!categories.Any())
            {
                ModelState.AddModelError("", "No categories available. Please add a category first.");
            }

            ViewBag.AuthorId = new SelectList(authors, "Id", "Name", selectedAuthorId);
            ViewBag.CategoryId = new SelectList(categories, "Id", "Name", selectedCategoryId);
        }

        // POST: Books/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create([Bind("Title,Description,PublishedYear,ImageUrl,AuthorId,CategoryId,TotalPages")] Book book)
        {
            ModelState.Remove("Author");
            ModelState.Remove("Category");

            if (ModelState.IsValid)
            {
                await _bookCatalogService.CreateBookAsync(book);
                return RedirectToAction(nameof(Index));
            }

            // Populate dropdowns again for display
            await PopulateDropdowns(book.AuthorId, book.CategoryId);

            return View(book);
        }

        // ⭐ Toggle Favorite
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleFavorite(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return Challenge();
            if (!await _bookCatalogService.ToggleFavoriteAsync(id, userId))
                return NotFound();

            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Books/Edit/5
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _bookCatalogService.GetBookAsync(id.Value);

            if (book == null)
            {
                return NotFound();
            }

            ViewBag.AuthorId = new SelectList(
                _context.Authors,
                "Id",
                "Name",
                book.AuthorId
            );

            ViewBag.CategoryId = new SelectList(
                _context.Categories,
                "Id",
                "Name",
                book.CategoryId
            );

            return View(book);
        }

        // POST: Books/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Title,Description,PublishedYear,ImageUrl,AuthorId,CategoryId,TotalPages")]
            Book book)
        {
            if (id != book.Id)
            {
                return NotFound();
            }

            // Remove navigation properties from ModelState
            ModelState.Remove("Author");
            ModelState.Remove("Category");

            if (ModelState.IsValid)
            {
                if (!await _bookCatalogService.UpdateBookAsync(book))
                    return NotFound();
                return RedirectToAction(nameof(Index));
            }

            // Populate dropdowns again for display
            await PopulateDropdowns(book.AuthorId, book.CategoryId);
            return View(book);
        }

        // GET: Books/Delete/5
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _bookCatalogService.GetBookAsync(id.Value, includeCatalogData: true);

            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }

        // POST: Books/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _bookCatalogService.DeleteBookAsync(id);
            return RedirectToAction(nameof(Index));
        }

        // POST: Books/CreateReview
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateReview(int bookId, [Bind("Rating,Comment")] Review review)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return Challenge();
            if (!await _context.Books.AnyAsync(b => b.Id == bookId))
                return NotFound();
            review.BookId = bookId;
            review.UserId = userId;
            ModelState.Remove(nameof(Review.Book));

            if (!ModelState.IsValid)
            {
                TempData["ReviewError"] = "Please select a rating from 1 to 5 and use a comment of at most 500 characters.";
                return RedirectToAction(nameof(Details), new { id = bookId });
            }

            if (!await _reviewService.CreateAsync(bookId, userId, review))
                return NotFound();

            return RedirectToAction(nameof(Details), new { id = bookId });
        }

        // GET: Books/Statistics
        public async Task<IActionResult> Statistics()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return View(await _statistics.GetBookStatisticsAsync(userId));
        }

        // GET: Books/ExportAsCsv
        public async Task<IActionResult> ExportAsCsv(
            string? searchString,
            int? authorId,
            int? categoryId,
            bool favoritesOnly = false,
            string sortBy = "title")
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var csv = await _export.ExportCsvAsync(searchString, authorId, categoryId, favoritesOnly, sortBy, userId);
            var fileName = $"books_export_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
        }

        // GET: Books/ExportAsJson
        public async Task<IActionResult> ExportAsJson(
            string? searchString,
            int? authorId,
            int? categoryId,
            bool favoritesOnly = false,
            string sortBy = "title")
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var json = await _export.ExportJsonAsync(searchString, authorId, categoryId, favoritesOnly, sortBy, userId);
            var fileName = $"books_export_{DateTime.Now:yyyyMMdd_HHmmss}.json";
            return File(System.Text.Encoding.UTF8.GetBytes(json), "application/json", fileName);
        }
    }
}
