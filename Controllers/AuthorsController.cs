using BookNest.Models;
using BookNest.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookNest.Controllers
{
    public class AuthorsController : Controller
    {
        private readonly ICatalogManagementService _catalog;

        public AuthorsController(ICatalogManagementService catalog)
        {
            _catalog = catalog;
        }

        // GET: Authors
        public async Task<IActionResult> Index(string? searchString)
        {
            if (!string.IsNullOrWhiteSpace(searchString))
                ViewData["SearchString"] = searchString;

            return View(await _catalog.SearchAuthorsAsync(searchString));
        }

        // GET: Authors/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var author = await _catalog.GetAuthorAsync(id.Value, includeBooks: true);

            if (author == null)
            {
                return NotFound();
            }

            return View(author);
        }

        // GET: Authors/Create
        [Authorize(Roles = "Administrator")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Authors/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create(
            [Bind("Id,Name,Biography")] Author author)
        {
            if (ModelState.IsValid)
            {
                await _catalog.CreateAuthorAsync(author);

                return RedirectToAction(nameof(Index));
            }

            return View(author);
        }

        // GET: Authors/Edit/5
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var author = await _catalog.GetAuthorAsync(id.Value);

            if (author == null)
            {
                return NotFound();
            }

            return View(author);
        }

        // POST: Authors/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,Name,Biography")] Author author)
        {
            if (id != author.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                if (!await _catalog.UpdateAuthorAsync(author))
                    return NotFound();

                return RedirectToAction(nameof(Index));
            }

            return View(author);
        }

        // GET: Authors/Delete/5
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var author = await _catalog.GetAuthorAsync(id.Value);

            if (author == null)
            {
                return NotFound();
            }

            return View(author);
        }

        // POST: Authors/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> DeleteConfirmed(int? id)
        {
            await _catalog.DeleteAuthorAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}