using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookNest.Tests;

public class LibraryStatisticsServiceTests
{
    [Fact]
    public async Task Home_UsesOnlyTheCurrentUsersFavoritesAndProgress()
    {
        await using var context = CreateContext();
        SeedCatalog(context);
        context.BookFavorites.AddRange(
            new BookFavorite { UserId = "one", BookId = 1 },
            new BookFavorite { UserId = "two", BookId = 2 });
        context.BookReadingProgress.AddRange(
            new BookReadingProgress { UserId = "one", BookId = 1, Status = ReadingStatus.Reading, PagesRead = 25 },
            new BookReadingProgress { UserId = "two", BookId = 2, Status = ReadingStatus.Finished, PagesRead = 90 });
        await context.SaveChangesAsync();

        var service = new LibraryStatisticsService(context);
        var first = await service.GetHomeAsync("one");
        var second = await service.GetHomeAsync("two");
        var anonymous = await service.GetHomeAsync(null);

        Assert.Equal(2, first.BooksCount);
        Assert.Equal(1, first.FavoritesCount);
        Assert.Equal(new[] { 1 }, first.FavoriteBookIds);
        Assert.Equal(new[] { 1 }, first.FavoriteBooks.Select(b => b.Id));
        Assert.Equal(new[] { 2, 1 }, first.RecentBooks.Select(b => b.Id));
        Assert.Equal("Author", first.RecentBooks[0].AuthorName);
        Assert.Equal(1, first.BooksReading);
        Assert.Equal(0, first.BooksFinished);
        Assert.Equal(25, first.TotalPagesRead);
        Assert.Equal(1, second.BooksFinished);
        Assert.Equal(90, second.TotalPagesRead);
        Assert.Equal(new[] { 2 }, second.FavoriteBookIds);
        Assert.Empty(anonymous.FavoriteBooks);
        Assert.Equal(0, anonymous.TotalPagesRead);
    }

    [Fact]
    public async Task BookStatistics_ExcludesUnapprovedReviewsAndRespectsFavoriteOwner()
    {
        await using var context = CreateContext();
        SeedCatalog(context);
        context.BookFavorites.Add(new BookFavorite { UserId = "one", BookId = 1 });
        context.Reviews.AddRange(
            new Review { BookId = 1, Rating = 2, IsApproved = true },
            new Review { BookId = 1, Rating = 5, IsApproved = false },
            new Review { BookId = 2, Rating = 4, IsApproved = true });
        await context.SaveChangesAsync();
        var service = new LibraryStatisticsService(context);

        var result = await service.GetBookStatisticsAsync("one");
        Assert.Equal(2, result.TotalBooks);
        Assert.Equal(1, result.TotalFavorites);
        Assert.Equal(2, result.TotalReviews);
        Assert.Equal(3, result.AverageRating);
        Assert.Equal(2, Assert.Single(result.PopularAuthors).BookCount);
        Assert.Equal(2, Assert.Single(result.PopularCategories).BookCount);
        Assert.Equal(new[] { 2, 1 }, result.TopRatedBooks.Select(b => b.Id));
        Assert.Equal(2, result.TopRatedBooks[1].AverageRating);
        Assert.Equal(1, result.TopRatedBooks[1].ReviewCount);
        Assert.Equal(0, (await service.GetBookStatisticsAsync("two")).TotalFavorites);
    }

    [Fact]
    public async Task BookStatistics_HandlesEmptyLibrary()
    {
        await using var context = CreateContext();
        var result = await new LibraryStatisticsService(context).GetBookStatisticsAsync(null);
        Assert.Equal(0, result.TotalReviews);
        Assert.Equal(0, result.AverageRating);
        Assert.Empty(result.TopRatedBooks);
        Assert.Empty(result.PopularAuthors);
    }

    private static ApplicationDbContext CreateContext() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static void SeedCatalog(ApplicationDbContext context)
    {
        context.Authors.Add(new Author { Id = 1, Name = "Author" });
        context.Categories.Add(new Category { Id = 1, Name = "Category" });
        context.Books.AddRange(
            new Book { Id = 1, Title = "First Book", AuthorId = 1, CategoryId = 1, PublishedYear = 2020 },
            new Book { Id = 2, Title = "Second Book", AuthorId = 1, CategoryId = 1, PublishedYear = 2021 });
    }
}
