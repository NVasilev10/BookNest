using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookNest.Tests;

public class CatalogManagementServiceTests
{
    [Fact]
    public async Task Authors_SearchDetailsUpdateAndMissingAuthor()
    {
        await using var context = CreateContext();
        var service = new CatalogManagementService(context);
        var author = new Author { Name = "Alice Writer", Biography = "Original" };
        await service.CreateAuthorAsync(author);
        await service.CreateAuthorAsync(new Author { Name = "Bob Writer" });
        context.Categories.Add(new Category { Id = 1, Name = "Fiction" });
        context.Books.Add(new Book { Title = "Example", AuthorId = author.Id, CategoryId = 1, PublishedYear = 2020 });
        await context.SaveChangesAsync();

        var result = await service.SearchAuthorsAsync("Alice");
        Assert.Equal(author.Id, Assert.Single(result).Id);
        Assert.Single(result[0].Books);
        Assert.Single((await service.GetAuthorAsync(author.Id, true))!.Books);
        Assert.Null(await service.GetAuthorAsync(999));
        Assert.True(await service.UpdateAuthorAsync(new Author { Id = author.Id, Name = "Alice Updated", Biography = "New" }));
        var updated = await service.GetAuthorAsync(author.Id);
        Assert.Equal("Alice Updated", updated!.Name);
        Assert.Equal("New", updated.Biography);
        Assert.False(await service.UpdateAuthorAsync(new Author { Id = 999, Name = "Missing" }));
    }

    [Fact]
    public async Task Categories_SearchUpdateAndDelete()
    {
        await using var context = CreateContext();
        var service = new CatalogManagementService(context);
        var category = new Category { Name = "Fiction", Description = "Original" };
        await service.CreateCategoryAsync(category);
        await service.CreateCategoryAsync(new Category { Name = "History" });

        Assert.Equal(category.Id, Assert.Single(await service.SearchCategoriesAsync("Fict")).Id);
        Assert.Null(await service.GetCategoryAsync(999));
        Assert.True(await service.UpdateCategoryAsync(new Category { Id = category.Id, Name = "Fantasy", Description = "Changed" }));
        var updated = await service.GetCategoryAsync(category.Id);
        Assert.Equal("Fantasy", updated!.Name);
        Assert.Equal("Changed", updated.Description);
        Assert.False(await service.UpdateCategoryAsync(new Category { Id = 999, Name = "Missing" }));
        await service.DeleteCategoryAsync(category.Id);
        Assert.Null(await service.GetCategoryAsync(category.Id));
        await service.DeleteCategoryAsync(999);
        Assert.Single(await service.SearchCategoriesAsync(null));
    }

    [Fact]
    public async Task Authors_DeleteRemovesOnlyTheSelectedAuthor()
    {
        await using var context = CreateContext();
        var service = new CatalogManagementService(context);
        var author = new Author { Name = "First" };
        await service.CreateAuthorAsync(author);
        await service.CreateAuthorAsync(new Author { Name = "Second" });
        Assert.Equal(CatalogDeleteResult.Deleted, await service.DeleteAuthorAsync(author.Id));
        Assert.Equal(CatalogDeleteResult.NotFound, await service.DeleteAuthorAsync(999));
        Assert.Equal(CatalogDeleteResult.NotFound, await service.DeleteAuthorAsync(null));
        Assert.Null(await service.GetAuthorAsync(author.Id));
        Assert.Equal("Second", Assert.Single(await service.SearchAuthorsAsync(null)).Name);
    }

    [Fact]
    public async Task AuthorsAndCategories_WithBooks_AreNotDeleted()
    {
        await using var context = CreateContext();
        var service = new CatalogManagementService(context);
        var author = new Author { Name = "Has Books" };
        var category = new Category { Name = "Fiction" };
        await service.CreateAuthorAsync(author);
        await service.CreateCategoryAsync(category);
        context.Books.Add(new Book { Title = "Kept Book", AuthorId = author.Id, CategoryId = category.Id, PublishedYear = 2020 });
        await context.SaveChangesAsync();

        Assert.Equal(CatalogDeleteResult.HasBooks, await service.DeleteAuthorAsync(author.Id));
        Assert.Equal(CatalogDeleteResult.HasBooks, await service.DeleteCategoryAsync(category.Id));
        Assert.NotNull(await service.GetAuthorAsync(author.Id));
        Assert.NotNull(await service.GetCategoryAsync(category.Id));
        Assert.Single(context.Books);
    }

    private static ApplicationDbContext CreateContext() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}
