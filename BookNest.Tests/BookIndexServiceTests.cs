using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookNest.Tests;

public class BookIndexServiceTests
{
    [Fact]
    public async Task GetPageAsync_FiltersClampsAndIncludesOnlyCurrentUsersProgress()
    {
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        context.Authors.Add(new Author { Id = 1, Name = "Author" });
        context.Categories.Add(new Category { Id = 1, Name = "Category" });
        context.Books.AddRange(Enumerable.Range(1, 3).Select(i => new Book
        {
            Id = i, Title = $"Book {i}", PublishedYear = 2020, AuthorId = 1, CategoryId = 1
        }));
        context.BookFavorites.AddRange(new BookFavorite { UserId = "one", BookId = 1 }, new BookFavorite { UserId = "two", BookId = 2 });
        context.BookReadingProgress.AddRange(
            new BookReadingProgress { UserId = "one", BookId = 3, PagesRead = 10 },
            new BookReadingProgress { UserId = "two", BookId = 3, PagesRead = 20 });
        await context.SaveChangesAsync();
        var service = new BookCatalogService(context);

        var page = await service.GetPageAsync("Book", 1, 1, false, "title", 999, 2, "one");
        Assert.Equal(3, page.ResultCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal(2, page.PageNumber);
        Assert.Equal(new[] { 3 }, page.Books.Select(b => b.Id));
        Assert.Equal(10, Assert.Single(page.ReadingProgress).Value.PagesRead);
        Assert.Equal(new[] { 1 }, page.FavoriteBookIds);
        Assert.Equal(1, page.AuthorId);
        Assert.Equal(1, page.CategoryId);
        Assert.Equal("title", page.SortBy);

        var favorites = await service.GetPageAsync(null, null, null, true, "title", -1, 0, "two");
        Assert.Equal(1, favorites.PageNumber);
        Assert.Equal(1, favorites.PageSize);
        Assert.Equal(new[] { 2 }, favorites.Books.Select(b => b.Id));
    }
}
