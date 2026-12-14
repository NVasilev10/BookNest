using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookNest.Tests;

public class BookManagementServiceTests
{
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
