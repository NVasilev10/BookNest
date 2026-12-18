using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookNest.Tests;

public class ReviewServiceTests
{
    [Theory]
    [InlineData("recent", new[] { 2, 1 })]
    [InlineData("oldest", new[] { 1, 2 })]
    [InlineData("highest", new[] { 1, 2 })]
    [InlineData("lowest", new[] { 2, 1 })]
    public async Task GetUserRatings_UsesLatestReviewPerBookAndSorts(string sortBy, int[] expectedBookIds)
    {
        await using var context = await SeedAsync();

        var ratings = await new ReviewService(context).GetUserRatingsAsync("reader", sortBy);

        Assert.Equal(expectedBookIds, ratings.Select(r => r.Book.Id));
    }

    [Fact]
    public async Task GetUserRatings_ReturnsOwnLatestRatingAndCommunityAverage()
    {
        await using var context = await SeedAsync();

        var ratings = await new ReviewService(context).GetUserRatingsAsync("reader", "recent");

        var first = ratings.Single(r => r.Book.Id == 1);
        Assert.Equal(5, first.MyRating);                 // the later of the two reviews
        Assert.Equal("Changed my mind", first.MyComment);
        Assert.Equal(3.5, first.AverageRating);          // (2 + 5) / 2
        Assert.Equal(2, first.TotalReviews);

        var second = ratings.Single(r => r.Book.Id == 2);
        Assert.Equal(4, second.MyRating);
        Assert.Equal(3, second.AverageRating);           // (4 + 2) / 2, the hidden 1-star is excluded
        Assert.Equal(2, second.TotalReviews);
        Assert.Empty(await new ReviewService(context).GetUserRatingsAsync("nobody", "recent"));
    }

    [Fact]
    public async Task GetAll_IncludesHiddenReviewsNewestFirst()
    {
        await using var context = await SeedAsync();

        var reviews = await new ReviewService(context).GetAllAsync();

        Assert.Equal(5, reviews.Count);
        Assert.Contains(reviews, r => !r.IsApproved);
        Assert.Equal(reviews.OrderByDescending(r => r.CreatedDate).Select(r => r.Id), reviews.Select(r => r.Id));
        Assert.All(reviews, r => Assert.NotNull(r.Book));
    }

    private static async Task<ApplicationDbContext> SeedAsync()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        context.Users.AddRange(new ApplicationUser { Id = "reader", UserName = "reader" }, new ApplicationUser { Id = "other", UserName = "other" });
        context.Authors.Add(new Author { Id = 1, Name = "Author" });
        context.Categories.Add(new Category { Id = 1, Name = "Category" });
        context.Books.AddRange(
            new Book { Id = 1, Title = "First", PublishedYear = 2000, AuthorId = 1, CategoryId = 1 },
            new Book { Id = 2, Title = "Second", PublishedYear = 2001, AuthorId = 1, CategoryId = 1 });
        context.Reviews.AddRange(
            new Review { BookId = 1, UserId = "reader", Rating = 2, Comment = "Meh", CreatedDate = new DateTime(2026, 1, 1) },
            new Review { BookId = 1, UserId = "reader", Rating = 5, Comment = "Changed my mind", CreatedDate = new DateTime(2026, 3, 1) },
            new Review { BookId = 2, UserId = "reader", Rating = 4, CreatedDate = new DateTime(2026, 4, 1) },
            new Review { BookId = 2, UserId = "other", Rating = 2, CreatedDate = new DateTime(2026, 2, 1) },
            new Review { BookId = 2, UserId = "other", Rating = 1, IsApproved = false, CreatedDate = new DateTime(2026, 5, 1) });
        await context.SaveChangesAsync();
        return context;
    }
}
