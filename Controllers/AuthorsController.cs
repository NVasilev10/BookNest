using BookNest.Models;
using BookNest.Services;
using BookNest.ViewModels;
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
            var authors = await _catalog.SearchAuthorsAsync(searchString);
            var model = new AuthorIndexViewModel
            {
                SearchString = searchString,
                Authors = authors.Select(author => new AuthorListItemViewModel
                {
                    Id = author.Id,
                    Name = author.Name,
                    Biography = author.Biography,
                    BookCount = author.Books.Count
                }).ToList()
            };
            return View(model);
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
        [Authorize(Roles = AppRoles.Administrator)]
        public IActionResult Create()
        {
            return View(new AuthorFormViewModel());
        }

        // POST: Authors/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Administrator)]
        public async Task<IActionResult> Create(AuthorFormViewModel model)
        {
            if (ModelState.IsValid)
            {
                await _catalog.CreateAuthorAsync(new Author { Name = model.Name, Biography = model.Biography });
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        // GET: Authors/Edit/5
        [Authorize(Roles = AppRoles.Administrator)]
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

            return View(new AuthorFormViewModel { Id = author.Id, Name = author.Name, Biography = author.Biography });
        }

        // POST: Authors/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Administrator)]
        public async Task<IActionResult> Edit(int id, AuthorFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var author = new Author { Id = model.Id, Name = model.Name, Biography = model.Biography };
                if (!await _catalog.UpdateAuthorAsync(author))
                    return NotFound();

                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        // GET: Authors/Delete/5
        [Authorize(Roles = AppRoles.Administrator)]
        public async Task<IActionResult> Delete(int? id)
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

            ViewBag.Error = TempData["Error"];
            return View(author);
        }

        // POST: Authors/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Administrator)]
        public async Task<IActionResult> DeleteConfirmed(int? id)
        {
            var result = await _catalog.DeleteAuthorAsync(id);
            if (result == CatalogDeleteResult.HasBooks)
            {
                TempData["Error"] = "Авторът не може да бъде изтрит, докато има книги. Първо изтрийте или преместете книгите му.";
                return RedirectToAction(nameof(Delete), new { id });
            }

            return RedirectToAction(nameof(Index));
        }
    }
}