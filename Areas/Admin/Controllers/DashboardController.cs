using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BookNest.Models;
using BookNest.Services;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace BookNest.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = AppRoles.Administrator)]
    public class DashboardController : Controller
    {
        private readonly IAdminDashboardService _dashboard;
        private readonly IUserRoleService _userRoles;

        public DashboardController(IAdminDashboardService dashboard, IUserRoleService userRoles)
        {
            _dashboard = dashboard;
            _userRoles = userRoles;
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
            var result = await _userRoles.ChangeRoleAsync(
                userId, AppRoles.Administrator, grantAdmin, User.FindFirstValue(ClaimTypes.NameIdentifier));
            if (result.Status == RoleChangeStatus.UserNotFound)
                return NotFound();

            TempData[result.IsError ? "Error" : "Message"] = result.Message;
            return RedirectToAction(nameof(Index));
        }
    }
}
