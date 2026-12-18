using BookNest.Data;
using BookNest.Models;
using BookNest.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Services;

public sealed class AdminDashboardService : IAdminDashboardService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminDashboardService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<AdminDashboardViewModel> GetDashboardAsync()
    {
        var users = await _userManager.Users.OrderBy(user => user.UserName).ToListAsync();
        var administrators = (await _userManager.GetUsersInRoleAsync(AppRoles.Administrator))
            .Select(user => user.Id).ToHashSet();

        return new AdminDashboardViewModel
        {
            TotalBooks = await _context.Books.CountAsync(),
            TotalAuthors = await _context.Authors.CountAsync(),
            TotalCategories = await _context.Categories.CountAsync(),
            TotalReviews = await _context.Reviews.CountAsync(),
            TotalUsers = users.Count,
            Users = users.Select(user => new AdminDashboardUserViewModel
            {
                Id = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                IsAdministrator = administrators.Contains(user.Id)
            }).ToList()
        };
    }
}
