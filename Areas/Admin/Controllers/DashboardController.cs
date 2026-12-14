using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BookNest.Models;
using BookNest.Services;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace BookNest.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Administrator")]
    public class DashboardController : Controller
    {
        private readonly IAdminDashboardService _dashboard;
        private readonly UserManager<ApplicationUser> _userManager;

        public DashboardController(IAdminDashboardService dashboard, UserManager<ApplicationUser> userManager)
        {
            _dashboard = dashboard;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var model = await _dashboard.GetDashboardAsync();

            ViewBag.Message = TempData["Message"];
            ViewBag.Error = TempData["Error"];
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> GrantAdministratorRole(string userId) => ChangeAdministratorRole(userId, grantAdmin: true);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> RevokeAdministratorRole(string userId) => ChangeAdministratorRole(userId, grantAdmin: false);

        private async Task<IActionResult> ChangeAdministratorRole(string userId, bool grantAdmin)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            var isAdministrator = await _userManager.IsInRoleAsync(user, "Administrator");
            if (grantAdmin == isAdministrator)
            {
                TempData["Message"] = grantAdmin
                    ? $"{user.UserName} вече има администраторски права."
                    : $"{user.UserName} няма администраторски права за премахване.";
                return RedirectToAction(nameof(Index));
            }

            if (!grantAdmin && user.Id == User.FindFirstValue(ClaimTypes.NameIdentifier))
            {
                TempData["Error"] = "Не можете да премахнете администраторската роля от собствения си акаунт.";
                return RedirectToAction(nameof(Index));
            }

            if (!grantAdmin)
            {
                var administrators = await _userManager.GetUsersInRoleAsync("Administrator");
                if (administrators.Count <= 1)
                {
                    TempData["Error"] = "Не може да бъде премахната ролята на последния администратор.";
                    return RedirectToAction(nameof(Index));
                }
            }

            var result = grantAdmin
                ? await _userManager.AddToRoleAsync(user, "Administrator")
                : await _userManager.RemoveFromRoleAsync(user, "Administrator");

            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join(" ", result.Errors.Select(error => error.Description));
            }
            else
            {
                var roleMessage = grantAdmin
                    ? $"На {user.UserName} е дадена администраторска роля."
                    : $"Администраторската роля на {user.UserName} е премахната.";
                var stampResult = await _userManager.UpdateSecurityStampAsync(user);

                if (stampResult.Succeeded)
                {
                    TempData["Message"] = $"{roleMessage} Потребителят трябва да влезе отново, за да се приложат промените.";
                }
                else
                {
                    TempData["Error"] = $"{roleMessage} Неуспешно обновяване на сесията: {string.Join(" ", stampResult.Errors.Select(error => error.Description))}";
                }
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
