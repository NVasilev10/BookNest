using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookNest.Tests;

public class BookCollectionServiceTests
{
    [Fact]
    public async Task AddBook_IgnoresDuplicatesAndRejectsMissingBook()
    {
        await using var context = await SeedAsync();
        var service = new BookCollectionService(context);
        var collection = new BookCollection { Name = "To read" };
        await service.CreateAsync(collection, "owner");

        Assert.True(await service.AddBookAsync(1, collection.Id, "owner"));
        Assert.True(await service.AddBookAsync(1, collection.Id, "owner"));
        Assert.False(await service.AddBookAsync(999, collection.Id, "owner"));
        Assert.False(await service.AddBookAsync(1, 999, "owner"));

        Assert.Single((await service.GetOwnedWithBooksAsync(collection.Id, "owner"))!.Books);
        Assert.True(await service.RemoveBookAsync(2, collection.Id, "owner")); // not in the collection: no-op
        Assert.Single((await service.GetOwnedWithBooksAsync(collection.Id, "owner"))!.Books);
    }

    [Fact]
    public async Task OtherUsers_CannotSeeChangeOrDeleteCollection()
    {
        await using var context = await SeedAsync();
        var service = new BookCollectionService(context);
        var collection = new BookCollection { Name = "Private", Description = "Mine" };
        await service.CreateAsync(collection, "owner");
        await service.AddBookAsync(1, collection.Id, "owner");

        Assert.Empty(await service.GetForUserAsync("intruder"));
        Assert.Null(await service.GetOwnedWithBooksAsync(collection.Id, "intruder"));
        Assert.False(await service.UpdateAsync(collection.Id, "intruder", "Hacked", null));
        Assert.False(await service.RemoveBookAsync(1, collection.Id, "intruder"));
        Assert.False(await service.DeleteAsync(collection.Id, "intruder"));

        var stored = await service.GetOwnedWithBooksAsync(collection.Id, "owner");
        Assert.Equal("Private", stored!.Name);
        Assert.Equal("Mine", stored.Description);
        Assert.Single(stored.Books);
        Assert.Single(await service.GetForUserAsync("owner"));
    }

    private static async Task<ApplicationDbContext> SeedAsync()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        context.Users.AddRange(new ApplicationUser { Id = "owner", UserName = "owner" }, new ApplicationUser { Id = "intruder", UserName = "intruder" });
        context.Authors.Add(new Author { Id = 1, Name = "Author" });
        context.Categories.Add(new Category { Id = 1, Name = "Category" });
        context.Books.AddRange(
            new Book { Id = 1, Title = "First", PublishedYear = 2000, AuthorId = 1, CategoryId = 1 },
            new Book { Id = 2, Title = "Second", PublishedYear = 2001, AuthorId = 1, CategoryId = 1 });
        await context.SaveChangesAsync();
        return context;
    }
}
