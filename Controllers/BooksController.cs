using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using BookNest.Models;
using BookNest.Services;
using BookNest.ViewModels;

namespace BookNest.Controllers
{
    public partial class BooksController : Controller
    {
        private readonly IBookCatalogService _bookCatalogService;
        private readonly IBookCollectionService _bookCollectionService;
        private readonly IReviewService _reviewService;
        private readonly ILibraryStatisticsService _statistics;
        private readonly IBookExportService _export;
        private readonly IReadingProgressService _readingProgress;

        public BooksController(
            IBookCatalogService bookCatalogService,
            IBookCollectionService bookCollectionService,
            IReviewService reviewService,
            ILibraryStatisticsService statistics,
            IBookExportService export,
            IReadingProgressService readingProgress)
        {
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
            if (userId == null)
                return Challenge();

            var favoriteBooks = await _bookCatalogService.GetFavoritesAsync(userId);
            return View(favoriteBooks);
        }

        // GET: Books/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var model = await _bookCatalogService.GetBookDetailsAsync(id.Value, userId);
            return model == null ? NotFound() : View(model);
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
        [Authorize(Roles = AppRoles.Administrator)]
        public async Task<IActionResult> Create()
        {
            return View(await PopulateDropdowns(new BookFormViewModel()));
        }

        private async Task<BookFormViewModel> PopulateDropdowns(BookFormViewModel model)
        {
            model.Authors = await _bookCatalogService.GetAuthorOptionsAsync(model.AuthorId);
            model.Categories = await _bookCatalogService.GetCategoryOptionsAsync(model.CategoryId);

            if (!model.Authors.Any())
                ModelState.AddModelError("", "No authors available. Please add an author first.");
            if (!model.Categories.Any())
                ModelState.AddModelError("", "No categories available. Please add a category first.");

            return model;
        }

        // POST: Books/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Administrator)]
        public async Task<IActionResult> Create(BookFormViewModel model)
        {
            if (ModelState.IsValid)
            {
                await _bookCatalogService.CreateBookAsync(ToBook(model));
                return RedirectToAction(nameof(Index));
            }

            return View(await PopulateDropdowns(model));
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
        [Authorize(Roles = AppRoles.Administrator)]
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

            var model = new BookFormViewModel
            {
                Id = book.Id,
                Title = book.Title,
                Description = book.Description,
                PublishedYear = book.PublishedYear,
                ImageUrl = book.ImageUrl,
                AuthorId = book.AuthorId,
                CategoryId = book.CategoryId,
                TotalPages = book.TotalPages
            };
            return View(await PopulateDropdowns(model));
        }

        // POST: Books/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Administrator)]
        public async Task<IActionResult> Edit(int id, BookFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                if (!await _bookCatalogService.UpdateBookAsync(ToBook(model)))
                    return NotFound();
                return RedirectToAction(nameof(Index));
            }

            return View(await PopulateDropdowns(model));
        }

        private static Book ToBook(BookFormViewModel model) => new()
        {
            Id = model.Id,
            Title = model.Title,
            Description = model.Description,
            PublishedYear = model.PublishedYear,
            ImageUrl = model.ImageUrl,
            AuthorId = model.AuthorId,
            CategoryId = model.CategoryId,
            TotalPages = model.TotalPages
        };

        // GET: Books/Delete/5
        [Authorize(Roles = AppRoles.Administrator)]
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
        [Authorize(Roles = AppRoles.Administrator)]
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
            if (!await _bookCatalogService.BookExistsAsync(bookId))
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
