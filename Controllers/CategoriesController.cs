using BookNest.Models;
using BookNest.Services;
using BookNest.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookNest.Controllers
{
    public class CategoriesController : Controller
    {
        private readonly ICatalogManagementService _catalog;

        public CategoriesController(ICatalogManagementService catalog)
        {
            _catalog = catalog;
        }

        // GET: Categories
        public async Task<IActionResult> Index(string? searchString)
        {
            var categories = await _catalog.SearchCategoriesAsync(searchString);
            var model = new CategoryIndexViewModel
            {
                SearchString = searchString,
                Categories = categories.Select(category => new CategoryListItemViewModel
                {
                    Id = category.Id,
                    Name = category.Name,
                    Description = category.Description,
                    BookCount = category.Books.Count
                }).ToList()
            };
            return View(model);
        }

        // GET: Categories/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _catalog.GetCategoryAsync(id.Value, includeBooks: true);

            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // GET: Categories/Create
        [Authorize(Roles = AppRoles.Administrator)]
        public IActionResult Create()
        {
            return View(new CategoryFormViewModel());
        }

        // POST: Categories/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Administrator)]
        public async Task<IActionResult> Create(CategoryFormViewModel model)
        {
            if (ModelState.IsValid)
            {
                await _catalog.CreateCategoryAsync(new Category { Name = model.Name, Description = model.Description });
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        // GET: Categories/Edit/5
        [Authorize(Roles = AppRoles.Administrator)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _catalog.GetCategoryAsync(id.Value);

            if (category == null)
            {
                return NotFound();
            }

            return View(new CategoryFormViewModel { Id = category.Id, Name = category.Name, Description = category.Description });
        }

        // POST: Categories/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Administrator)]
        public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var category = new Category { Id = model.Id, Name = model.Name, Description = model.Description };
                if (!await _catalog.UpdateCategoryAsync(category))
                    return NotFound();

                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        // GET: Categories/Delete/5
        [Authorize(Roles = AppRoles.Administrator)]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _catalog.GetCategoryAsync(id.Value, includeBooks: true);

            if (category == null)
            {
                return NotFound();
            }

            ViewBag.Error = TempData["Error"];
            return View(category);
        }

        // POST: Categories/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = AppRoles.Administrator)]
        public async Task<IActionResult> DeleteConfirmed(int? id)
        {
            var result = await _catalog.DeleteCategoryAsync(id);
            if (result == CatalogDeleteResult.HasBooks)
            {
                TempData["Error"] = "Категорията не може да бъде изтрита, докато съдържа книги. Първо преместете книгите в друга категория.";
                return RedirectToAction(nameof(Delete), new { id });
            }

            return RedirectToAction(nameof(Index));
        }
    }
}