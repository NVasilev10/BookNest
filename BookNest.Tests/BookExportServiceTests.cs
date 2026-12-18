using System.Globalization;
using System.Text.Json;
using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookNest.Tests;

public class BookExportServiceTests
{
    [Fact]
    public async Task Exports_UseSameFilterAndApprovedReviews_WithValidCsvEscaping()
    {
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        context.Authors.Add(new Author { Id = 1, Name = "Author, Name" });
        context.Categories.Add(new Category { Id = 1, Name = "Fiction" });
        context.Books.AddRange(
            new Book { Id = 1, Title = "Book \"One\"", PublishedYear = 2020, AuthorId = 1, CategoryId = 1 },
            new Book { Id = 2, Title = "Book Two", PublishedYear = 2021, AuthorId = 1, CategoryId = 1 });
        context.BookFavorites.Add(new BookFavorite { UserId = "one", BookId = 1 });
        context.Reviews.AddRange(
            new Review { BookId = 1, Rating = 2, IsApproved = true },
            new Review { BookId = 1, Rating = 3, IsApproved = true },
            new Review { BookId = 1, Rating = 5, IsApproved = false });
        await context.SaveChangesAsync();
        var service = new BookExportService(context, new BookCatalogService(context));
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("bg-BG");
            var csv = await service.ExportCsvAsync(null, 1, 1, true, "title", "one");
            Assert.Contains("\"Book \"\"One\"\"\",\"Author, Name\",\"Fiction\",2020,True,2.5", csv);
            Assert.DoesNotContain("Book Two", csv);

            var json = await service.ExportJsonAsync(null, 1, 1, true, "title", "one");
            using var document = JsonDocument.Parse(json);
            var book = Assert.Single(document.RootElement.EnumerateArray());
            Assert.Equal(1, book.GetProperty("Id").GetInt32());
            Assert.True(book.GetProperty("IsFavorite").GetBoolean());
            Assert.Equal(2.5, book.GetProperty("AverageRating").GetDouble());
            Assert.Equal(2, book.GetProperty("ReviewCount").GetInt32());
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Fact]
    public async Task CsvExport_NeutralizesFormulaPrefixes()
    {
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        context.Authors.Add(new Author { Id = 1, Name = "@SUM(A1)" });
        context.Categories.Add(new Category { Id = 1, Name = "-2+3" });
        context.Books.Add(new Book { Id = 1, Title = "=HYPERLINK(\"http://evil\")", PublishedYear = 2020, AuthorId = 1, CategoryId = 1 });
        await context.SaveChangesAsync();
        var service = new BookExportService(context, new BookCatalogService(context));

        var csv = await service.ExportCsvAsync(null, null, null, false, "title", null);

        Assert.Contains("\"'=HYPERLINK(\"\"http://evil\"\")\",\"'@SUM(A1)\",\"'-2+3\"", csv);
    }
}
