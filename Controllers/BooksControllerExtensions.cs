using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using BookNest.ViewModels;

namespace BookNest.Controllers
{
    // Extension methods for BooksController - New Features (Author Profile & Collections)
    public partial class BooksController : Controller
    {
        // GET: Books/AuthorProfile/5
        public async Task<IActionResult> AuthorProfile(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var profile = await _bookCatalogService.GetAuthorProfileAsync(id.Value);
            return profile == null ? NotFound() : View(profile);
        }

        // GET: Books/MyCollections
        [Authorize]
        public async Task<IActionResult> MyCollections()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return Challenge();

            var collections = await _bookCollectionService.GetForUserAsync(userId);
            return View(collections);
        }

        // GET: Books/CollectionBooks/5
        [Authorize]
        public async Task<IActionResult> CollectionBooks(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return NotFound();

            var collection = await _bookCollectionService.GetOwnedWithBooksAsync(id.Value, userId);
            if (collection == null)
            {
                return NotFound();
            }

            return View(collection);
        }

        // GET: Books/MyRatings
        [Authorize]
        public async Task<IActionResult> MyRatings(string sortBy = "recent")
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return Challenge();
            var viewModels = await _reviewService.GetUserRatingsAsync(userId, sortBy);

            ViewData["SortBy"] = sortBy;
            ViewData["RatingCount"] = viewModels.Count;

            return View(viewModels);
        }

        // GET: Books/CreateCollection
        [Authorize]
        public IActionResult CreateCollection()
        {
            return View();
        }

        // POST: Books/CreateCollection
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCollection([Bind("Name,Description")] BookCollection collection)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return Challenge();
            if (ModelState.IsValid)
            {
                await _bookCollectionService.CreateAsync(collection, userId);
                return RedirectToAction(nameof(MyCollections));
            }
            return View(collection);
        }

        // GET: Books/EditCollection/5
        [Authorize]
        public async Task<IActionResult> EditCollection(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return NotFound();

            var collection = await _bookCollectionService.GetOwnedAsync(id.Value, userId);
            if (collection == null)
            {
                return NotFound();
            }

            return View(collection);
        }

        // POST: Books/UpdateCollection
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCollection(int id, [Bind("Id,Name,Description")] BookCollection collection)
        {
            if (id != collection.Id)
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return NotFound();

            if (!ModelState.IsValid && await _bookCollectionService.GetOwnedAsync(id, userId) == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                if (!await _bookCollectionService.UpdateAsync(id, userId, collection.Name, collection.Description))
                    return NotFound();

                return RedirectToAction(nameof(CollectionBooks), new { id = collection.Id });
            }
            return View("EditCollection", collection);
        }

        // POST: Books/AddToCollection
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCollection(int bookId, int collectionId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null || !await _bookCollectionService.AddBookAsync(bookId, collectionId, userId))
                return NotFound();

            return RedirectToAction(nameof(Details), new { id = bookId });
        }

        // POST: Books/RemoveFromCollection
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFromCollection(int bookId, int collectionId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null || !await _bookCollectionService.RemoveBookAsync(bookId, collectionId, userId))
                return NotFound();

            return RedirectToAction(nameof(CollectionBooks), new { id = collectionId });
        }

        // POST: Books/DeleteCollection
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCollection(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null || !await _bookCollectionService.DeleteAsync(id, userId))
                return NotFound();

            return RedirectToAction(nameof(MyCollections));
        }

    }
}
