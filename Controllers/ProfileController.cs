using System.Security.Claims;
using BookNest.Models;
using BookNest.Services;
using BookNest.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BookNest.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly IProfileService _profile;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public ProfileController(IProfileService profile, UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _profile = profile;
            _userManager = userManager;
            _signInManager = signInManager;
        }

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        // GET: Profile
        public async Task<IActionResult> Index()
        {
            if (CurrentUserId is not { } userId)
                return Challenge();

            var model = await _profile.GetProfileAsync(userId);
            return model == null ? NotFound() : View(model);
        }

        // GET: Profile/Edit
        public async Task<IActionResult> Edit()
        {
            if (CurrentUserId is not { } userId)
                return Challenge();

            var model = await _profile.GetEditModelAsync(userId);
            return model == null ? NotFound() : View(model);
        }

        // POST: Profile/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditProfileViewModel model)
        {
            if (CurrentUserId is not { } userId)
                return Challenge();
            if (!ModelState.IsValid)
                return View(model);

            var result = await _profile.UpdateProfileAsync(userId, model);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error);
                return View(model);
            }

            TempData["Message"] = "Профилът е обновен.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Profile/ChangePassword
        public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

        // POST: Profile/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Challenge();

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    var key = error.Code == nameof(IdentityErrorDescriber.PasswordMismatch)
                        ? nameof(model.CurrentPassword)
                        : nameof(model.NewPassword);
                    var message = error.Code == nameof(IdentityErrorDescriber.PasswordMismatch)
                        ? "Текущата парола е грешна."
                        : error.Description;
                    ModelState.AddModelError(key, message);
                }
                return View(model);
            }

            // Changing the password rotates the security stamp; refresh this session so the user stays signed in.
            await _signInManager.RefreshSignInAsync(user);
            TempData["Message"] = "Паролата е сменена.";
            return RedirectToAction(nameof(Index));
        }
    }
}
