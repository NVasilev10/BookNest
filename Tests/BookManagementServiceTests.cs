using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookNest.Tests;

public class BookManagementServiceTests
{
    [Fact]
    public async Task Details_LoadsApprovedReviewsAndOnlyCurrentUsersPrivateData()
    {
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        context.Authors.Add(new Author { Id = 1, Name = "Author" });
        context.Categories.Add(new Category { Id = 1, Name = "Category" });
        var book = new Book { Id = 1, Title = "Book", PublishedYear = 2020, AuthorId = 1, CategoryId = 1 };
        context.Books.Add(book);
        context.Reviews.AddRange(
            new Review { BookId = 1, UserId = "one", Rating = 4, IsApproved = true },
            new Review { BookId = 1, UserId = "two", Rating = 1, IsApproved = false });
        context.BookFavorites.Add(new BookFavorite { UserId = "one", BookId = 1 });
        context.BookReadingProgress.Add(new BookReadingProgress { UserId = "one", BookId = 1, PagesRead = 12 });
        context.BookCollections.Add(new BookCollection { Id = 1, UserId = "one", Name = "My collection", Books = new List<Book> { book } });
        await context.SaveChangesAsync();
        var service = new BookCatalogService(context);

        var details = await service.GetBookDetailsAsync(1, "one");
        Assert.NotNull(details);
        Assert.Equal(4, details.AverageRating);
        Assert.Equal(1, details.ReviewCount);
        Assert.True(details.IsFavorite);
        Assert.Equal(12, details.ReadingProgress?.PagesRead);
        Assert.Equal("My collection", Assert.Single(details.Collections).Name);
        Assert.Single(details.Book.Reviews);
        Assert.Null(await service.GetBookDetailsAsync(999, "one"));

        var anonymousDetails = await service.GetBookDetailsAsync(1, null);
        Assert.NotNull(anonymousDetails);
        Assert.False(anonymousDetails.IsFavorite);
        Assert.Null(anonymousDetails.ReadingProgress);
        Assert.Empty(anonymousDetails.Collections);
    }

    [Fact]
    public async Task BookCrud_UpdatesCatalogFieldsWithoutOverwritingLegacyProgress()
    {
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var service = new BookCatalogService(context);
        var book = new Book { Title = "Original", PublishedYear = 2020, AuthorId = 1, CategoryId = 1, PagesRead = 25, IsFavorite = true };
        await service.CreateBookAsync(book);

        Assert.True(await service.UpdateBookAsync(new Book { Id = book.Id, Title = "Updated", PublishedYear = 2021, AuthorId = 2, CategoryId = 3, TotalPages = 200 }));
        var updated = await service.GetBookAsync(book.Id);
        Assert.NotNull(updated);
        Assert.Equal("Updated", updated.Title);
        Assert.Equal(2021, updated.PublishedYear);
        Assert.Equal(2, updated.AuthorId);
        Assert.Equal(3, updated.CategoryId);
        Assert.Equal(200, updated.TotalPages);
        Assert.Equal(25, updated.PagesRead);
        Assert.True(updated.IsFavorite);
        Assert.False(await service.UpdateBookAsync(new Book { Id = 999, Title = "Missing" }));

        await service.DeleteBookAsync(book.Id);
        Assert.Null(await service.GetBookAsync(book.Id));
        await service.DeleteBookAsync(999);
    }
}
