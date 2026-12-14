using System.Security.Claims;
using BookNest.Controllers;
using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using BookNest.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace BookNest.Tests;

public class ReadingProgressTests
{
    [Fact]
    public async Task UpdateReadingProgress_SavesSeparatelyForEachUser()
    {
        await using var context = CreateContext();
        context.Books.Add(new Book { Id = 1, Title = "Test Book", PublishedYear = 2020, AuthorId = 1, CategoryId = 1, TotalPages = 200 });
        await context.SaveChangesAsync();
        var first = CreateController(context, "first");
        var second = CreateController(context, "second");

        await first.UpdateReadingProgress(1, new ReadingProgressInputModel { Status = ReadingStatus.Reading, PagesRead = 50 });
        await second.UpdateReadingProgress(1, new ReadingProgressInputModel { Status = ReadingStatus.Finished, PagesRead = 200 });
        await first.UpdateReadingProgress(1, new ReadingProgressInputModel { Status = ReadingStatus.Reading, PagesRead = 75 });

        var progress = await context.BookReadingProgress.OrderBy(p => p.UserId).ToListAsync();
        Assert.Equal(2, progress.Count);
        Assert.Equal(("first", ReadingStatus.Reading, 75), (progress[0].UserId, progress[0].Status, progress[0].PagesRead));
        Assert.Equal(("second", ReadingStatus.Finished, 200), (progress[1].UserId, progress[1].Status, progress[1].PagesRead));
    }

    [Fact]
    public async Task UpdateReadingProgress_RejectsInvalidPageCountAndDates()
    {
        await using var context = CreateContext();
        context.Books.Add(new Book { Id = 1, Title = "Test Book", PublishedYear = 2020, AuthorId = 1, CategoryId = 1, TotalPages = 100 });
        await context.SaveChangesAsync();
        var controller = CreateController(context, "first");

        await controller.UpdateReadingProgress(1, new ReadingProgressInputModel
        {
            PagesRead = 101,
            StartDate = new DateTime(2026, 2, 1),
            FinishDate = new DateTime(2026, 1, 1)
        });

        Assert.False(controller.ModelState.IsValid);
        Assert.True(controller.ModelState.ContainsKey(nameof(ReadingProgressInputModel.PagesRead)));
        Assert.True(controller.ModelState.ContainsKey(nameof(ReadingProgressInputModel.FinishDate)));
        Assert.NotNull(controller.TempData["ProgressError"]);
        Assert.Empty(await context.BookReadingProgress.ToListAsync());
        Assert.IsType<NotFoundResult>(await CreateController(context, "first").UpdateReadingProgress(99, new ReadingProgressInputModel()));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task SaveAsync_RejectsOutOfRangePages(int pages)
    {
        await using var context = CreateContext();
        context.Books.Add(new Book { Id = 1, Title = "Test Book", PublishedYear = 2020, AuthorId = 1, CategoryId = 1, TotalPages = 100 });
        await context.SaveChangesAsync();
        var result = await new ReadingProgressService(context).SaveAsync(1, "first", new ReadingProgressInputModel { PagesRead = pages });
        Assert.Equal(ReadingProgressResult.InvalidPages, result);
        Assert.Empty(await context.BookReadingProgress.ToListAsync());
    }

    [Fact]
    public async Task SaveAsync_RejectsInvalidStatus()
    {
        await using var context = CreateContext();
        context.Books.Add(new Book { Id = 1, Title = "Test Book", PublishedYear = 2020, AuthorId = 1, CategoryId = 1 });
        await context.SaveChangesAsync();
        var result = await new ReadingProgressService(context).SaveAsync(1, "first", new ReadingProgressInputModel { Status = (ReadingStatus)999 });
        Assert.Equal(ReadingProgressResult.InvalidStatus, result);
        Assert.Empty(await context.BookReadingProgress.ToListAsync());
    }

    private static ApplicationDbContext CreateContext() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static BooksController CreateController(ApplicationDbContext context, string userId)
    {
        var http = new DefaultHttpContext();
        http.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId) }, "test"));
        return new BooksController(context, new BookCatalogService(context), new BookCollectionService(context), new ReviewService(context), new LibraryStatisticsService(context), new BookExportService(context, new BookCatalogService(context)), new ReadingProgressService(context))
        {
            ControllerContext = new ControllerContext { HttpContext = http },
            TempData = new TempDataDictionary(http, Mock.Of<ITempDataProvider>())
        };
    }
}
