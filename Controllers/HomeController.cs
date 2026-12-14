using System.Security.Claims;
using BookNest.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookNest.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILibraryStatisticsService _statistics;

        public HomeController(ILibraryStatisticsService statistics)
        {
            _statistics = statistics;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return View(await _statistics.GetHomeAsync(userId));
        }
    }
}