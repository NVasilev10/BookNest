using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookNest.Tests;

public class RatingsAndAuthorProfileTests
{
    [Fact]
    public async Task Profile_ExcludesUnapprovedReviewsAndReturnsNullForMissingAuthor()
    {
        await using var context = CreateContext();
        Seed(context);
        await context.SaveChangesAsync();
        var service = new BookCatalogService(context);
        var profile = await service.GetAuthorProfileAsync(1);
        Assert.NotNull(profile);
        Assert.Equal(2, profile.Books.Count);
        Assert.Equal(2, profile.TotalReviews);
        Assert.Equal(3, profile.AverageRating);
        Assert.Equal(1, profile.TotalComments);
        Assert.All(profile.Books.SelectMany(b => b.Reviews), review => Assert.True(review.IsApproved));
        Assert.Null(await service.GetAuthorProfileAsync(99));
    }

    [Fact]
    public async Task Ratings_KeepOwnHiddenReviewButExcludeItFromCommunityAverage()
    {
        await using var context = CreateContext();
        Seed(context);
        await context.SaveChangesAsync();
        var service = new ReviewService(context);
        var ratings = await service.GetUserRatingsAsync("user", "highest");
        Assert.Equal(new[] { 1, 2 }, ratings.Select(r => r.Book.Id));
        Assert.Equal(5, ratings[0].MyRating);
        Assert.Equal("Hidden", ratings[0].MyComment);
        Assert.Equal(2, ratings[0].AverageRating);
        Assert.Equal(1, ratings[0].TotalReviews);
        Assert.Equal(4, ratings[1].AverageRating);
        Assert.Empty(await service.GetUserRatingsAsync("other-user", "recent"));
    }

    private static ApplicationDbContext CreateContext() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static void Seed(ApplicationDbContext context)
    {
        context.Authors.Add(new Author { Id = 1, Name = "Author" });
        context.Categories.Add(new Category { Id = 1, Name = "Category" });
        context.Books.AddRange(
            new Book { Id = 1, Title = "Book One", PublishedYear = 2020, AuthorId = 1, CategoryId = 1 },
            new Book { Id = 2, Title = "Book Two", PublishedYear = 2021, AuthorId = 1, CategoryId = 1 });
        context.Reviews.AddRange(
            new Review { BookId = 1, UserId = "user", Rating = 5, Comment = "Hidden", IsApproved = false, CreatedDate = new DateTime(2026, 2, 1) },
            new Review { BookId = 1, UserId = "another", Rating = 2, Comment = "Public", IsApproved = true },
            new Review { BookId = 2, UserId = "user", Rating = 4, IsApproved = true, CreatedDate = new DateTime(2026, 1, 1) });
    }
}
