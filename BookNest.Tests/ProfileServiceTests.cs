using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using BookNest.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BookNest.Tests;

public class ProfileServiceTests
{
    [Fact]
    public async Task GetProfile_CountsOnlyTheUsersOwnData()
    {
        await using var provider = await CreateProviderAsync();
        var context = provider.GetRequiredService<ApplicationDbContext>();
        var me = await CreateUserAsync(provider, "me", AppRoles.User);
        var other = await CreateUserAsync(provider, "other", AppRoles.User);
        context.Authors.Add(new Author { Id = 1, Name = "Author" });
        context.Categories.Add(new Category { Id = 1, Name = "Category" });
        context.Books.AddRange(Enumerable.Range(1, 7).Select(i => new Book
        {
            Id = i, Title = $"Book {i}", PublishedYear = 2000 + i, AuthorId = 1, CategoryId = 1, TotalPages = 200
        }));
        context.BookFavorites.AddRange(
            new BookFavorite { UserId = me.Id, BookId = 1 },
            new BookFavorite { UserId = me.Id, BookId = 2 },
            new BookFavorite { UserId = other.Id, BookId = 3 });
        context.BookCollections.AddRange(new BookCollection { Name = "Mine", UserId = me.Id }, new BookCollection { Name = "Theirs", UserId = other.Id });
        context.BookReadingProgress.AddRange(
            new BookReadingProgress { UserId = me.Id, BookId = 1, Status = ReadingStatus.Reading, PagesRead = 50 },
            new BookReadingProgress { UserId = me.Id, BookId = 2, Status = ReadingStatus.Finished, PagesRead = 200 },
            new BookReadingProgress { UserId = me.Id, BookId = 3, Status = ReadingStatus.WantToRead },
            new BookReadingProgress { UserId = other.Id, BookId = 1, Status = ReadingStatus.Reading, PagesRead = 199 });
        // Six reviews by me (one hidden), one by someone else.
        context.Reviews.AddRange(Enumerable.Range(1, 6).Select(i => new Review
        {
            BookId = i, UserId = me.Id, Rating = i <= 3 ? 4 : 2, IsApproved = i != 6, CreatedDate = new DateTime(2026, 1, i)
        }));
        context.Reviews.Add(new Review { BookId = 7, UserId = other.Id, Rating = 5 });
        await context.SaveChangesAsync();

        var profile = await provider.GetRequiredService<IProfileService>().GetProfileAsync(me.Id);

        Assert.NotNull(profile);
        Assert.Equal("me", profile.UserName);
        Assert.Equal(new[] { AppRoles.User }, profile.Roles);
        Assert.Equal(2, profile.FavoritesCount);
        Assert.Equal(1, profile.CollectionsCount);
        Assert.Equal(6, profile.ReviewsCount);
        Assert.Equal(3, profile.AverageGivenRating);
        Assert.Equal((1, 1, 1), (profile.WantToReadCount, profile.ReadingCount, profile.FinishedCount));
        Assert.Equal(250, profile.TotalPagesRead);

        var reading = Assert.Single(profile.CurrentlyReading);
        Assert.Equal((1, 50, 25), (reading.BookId, reading.PagesRead, reading.ProgressPercentage));

        Assert.Equal(new[] { 6, 5, 4, 3, 2 }, profile.RecentReviews.Select(r => r.BookId)); // newest five
        Assert.False(profile.RecentReviews[0].IsApproved);                                  // own hidden review is still listed
    }

    [Fact]
    public async Task GetProfile_ForMissingUser_ReturnsNull()
    {
        await using var provider = await CreateProviderAsync();
        var service = provider.GetRequiredService<IProfileService>();

        Assert.Null(await service.GetProfileAsync("missing"));
        Assert.Null(await service.GetEditModelAsync("missing"));
        Assert.False((await service.UpdateProfileAsync("missing", new EditProfileViewModel { Email = "x@example.test" })).Succeeded);
    }

    [Fact]
    public async Task UpdateProfile_ChangesNamesAndEmail_ButRejectsAnotherUsersEmail()
    {
        await using var provider = await CreateProviderAsync();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var service = provider.GetRequiredService<IProfileService>();
        var me = await CreateUserAsync(provider, "me");
        await CreateUserAsync(provider, "other");

        var taken = await service.UpdateProfileAsync(me.Id, new EditProfileViewModel { Email = "OTHER@example.test", FirstName = "Ivan" });
        Assert.False(taken.Succeeded);
        Assert.Single(taken.Errors);
        Assert.Null((await userManager.FindByIdAsync(me.Id))!.FirstName);

        var updated = await service.UpdateProfileAsync(me.Id, new EditProfileViewModel { Email = "new@example.test", FirstName = "  Ivan ", LastName = " " });
        Assert.True(updated.Succeeded);

        var stored = await userManager.FindByEmailAsync("new@example.test");
        Assert.Equal(me.Id, stored!.Id);
        Assert.Equal("Ivan", stored.FirstName);
        Assert.Null(stored.LastName);
        Assert.NotNull(stored.UpdatedAt);

        var edit = await service.GetEditModelAsync(me.Id);
        Assert.Equal(("new@example.test", "Ivan"), (edit!.Email, edit.FirstName));
    }

    private static async Task<ServiceProvider> CreateProviderAsync()
    {
        var services = new ServiceCollection();
        var databaseName = Guid.NewGuid().ToString();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = false;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        services.AddScoped<IProfileService, ProfileService>();
        var provider = services.BuildServiceProvider();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AppRoles.All)
            await roleManager.CreateAsync(new IdentityRole(role));
        return provider;
    }

    private static async Task<ApplicationUser> CreateUserAsync(IServiceProvider provider, string name, params string[] roles)
    {
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = name, Email = $"{name}@example.test" };
        Assert.True((await userManager.CreateAsync(user, "password1")).Succeeded);
        foreach (var role in roles)
            Assert.True((await userManager.AddToRoleAsync(user, role)).Succeeded);
        return user;
    }
}
