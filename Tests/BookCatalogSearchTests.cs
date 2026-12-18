using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookNest.Tests;

public class BookCatalogSearchTests
{
    [Theory]
    [InlineData("hobbit", 1)]        // title
    [InlineData("DRAGON", 1)]        // description, case-insensitive
    [InlineData("le guin", 2)]       // author name
    public async Task Search_MatchesTitleDescriptionOrAuthorName(string search, int expectedBookId)
    {
        await using var context = CreateContext();
        context.Authors.AddRange(new Author { Id = 1, Name = "J.R.R. Tolkien" }, new Author { Id = 2, Name = "Ursula K. Le Guin" });
        context.Categories.Add(new Category { Id = 1, Name = "Fantasy" });
        context.Books.AddRange(
            new Book { Id = 1, Title = "The Hobbit", Description = "A story with a dragon", PublishedYear = 1937, AuthorId = 1, CategoryId = 1 },
            new Book { Id = 2, Title = "A Wizard of Earthsea", PublishedYear = 1968, AuthorId = 2, CategoryId = 1 });
        await context.SaveChangesAsync();

        var books = await new BookCatalogService(context).Search(search, null, null, false, "title", null).ToListAsync();

        Assert.Equal(new[] { expectedBookId }, books.Select(b => b.Id));
    }

    [Theory]
    [InlineData("title", new[] { 2, 1, 3 })]
    [InlineData("newest", new[] { 3, 1, 2 })]
    [InlineData("oldest", new[] { 2, 1, 3 })]
    [InlineData("rating_high", new[] { 1, 2, 3 })]
    [InlineData("rating_low", new[] { 3, 2, 1 })]
    [InlineData("unknown", new[] { 2, 1, 3 })] // falls back to title
    public async Task Search_SortsByRequestedOrder(string sortBy, int[] expectedIds)
    {
        await using var context = CreateContext();
        context.Authors.Add(new Author { Id = 1, Name = "Author" });
        context.Categories.Add(new Category { Id = 1, Name = "Category" });
        context.Books.AddRange(
            new Book { Id = 1, Title = "B Book", PublishedYear = 2000, AuthorId = 1, CategoryId = 1 },
            new Book { Id = 2, Title = "A Book", PublishedYear = 1990, AuthorId = 1, CategoryId = 1 },
            new Book { Id = 3, Title = "C Book", PublishedYear = 2010, AuthorId = 1, CategoryId = 1 });
        context.Reviews.AddRange(
            new Review { BookId = 1, Rating = 4, IsApproved = true },
            new Review { BookId = 2, Rating = 2, IsApproved = true },
            new Review { BookId = 3, Rating = 5, IsApproved = false }); // hidden: book 3 counts as unrated
        await context.SaveChangesAsync();

        var books = await new BookCatalogService(context).Search(null, null, null, false, sortBy, null).ToListAsync();

        Assert.Equal(expectedIds, books.Select(b => b.Id));
    }

    [Fact]
    public async Task BookCrud_HandlesMissingBooks()
    {
        await using var context = CreateContext();
        var service = new BookCatalogService(context);

        Assert.False(await service.BookExistsAsync(1));
        Assert.Null(await service.GetBookAsync(1));
        Assert.False(await service.UpdateBookAsync(new Book { Id = 1, Title = "Missing", AuthorId = 1, CategoryId = 1 }));
        await service.DeleteBookAsync(1); // no exception for a missing book
        Assert.Null(await service.GetBookDetailsAsync(1, "user"));
    }

    private static ApplicationDbContext CreateContext() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}
