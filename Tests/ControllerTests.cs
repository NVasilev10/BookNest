using System.Security.Claims;
using BookNest.Areas.Admin.Controllers;
using BookNest.Controllers;
using BookNest.Models;
using BookNest.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using Xunit;

namespace BookNest.Tests;

// Controller tests with mocked services: they check how service results are mapped to HTTP results and messages.
public class ControllerTests
{
    [Fact]
    public async Task AuthorDelete_WithBooks_RedirectsBackToConfirmationWithError()
    {
        var catalog = new Mock<ICatalogManagementService>();
        catalog.Setup(c => c.DeleteAuthorAsync(5)).ReturnsAsync(CatalogDeleteResult.HasBooks);
        var controller = WithContext(new AuthorsController(catalog.Object));

        var result = Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(5));

        Assert.Equal(nameof(AuthorsController.Delete), result.ActionName);
        Assert.Equal(5, result.RouteValues!["id"]);
        Assert.NotNull(controller.TempData["Error"]);
    }

    [Theory]
    [InlineData(CatalogDeleteResult.Deleted)]
    [InlineData(CatalogDeleteResult.NotFound)]
    public async Task CategoryDelete_WithoutBooks_RedirectsToIndex(CatalogDeleteResult deleteResult)
    {
        var catalog = new Mock<ICatalogManagementService>();
        catalog.Setup(c => c.DeleteCategoryAsync(3)).ReturnsAsync(deleteResult);
        var controller = WithContext(new CategoriesController(catalog.Object));

        var result = Assert.IsType<RedirectToActionResult>(await controller.DeleteConfirmed(3));

        Assert.Equal(nameof(CategoriesController.Index), result.ActionName);
        Assert.Null(controller.TempData["Error"]);
    }

    [Fact]
    public async Task CreateReview_InvalidRating_DoesNotSaveAndShowsError()
    {
        var catalog = new Mock<IBookCatalogService>();
        catalog.Setup(c => c.BookExistsAsync(1)).ReturnsAsync(true);
        var reviews = new Mock<IReviewService>(MockBehavior.Strict);
        var controller = WithContext(CreateBooksController(catalog.Object, reviews.Object), "reader");
        controller.ModelState.AddModelError(nameof(Review.Rating), "Invalid rating");

        var result = Assert.IsType<RedirectToActionResult>(await controller.CreateReview(1, new Review { Rating = 9 }));

        Assert.Equal(nameof(BooksController.Details), result.ActionName);
        Assert.NotNull(controller.TempData["ReviewError"]);
        reviews.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateReview_ValidReview_IsSavedForCurrentUser()
    {
        var catalog = new Mock<IBookCatalogService>();
        catalog.Setup(c => c.BookExistsAsync(1)).ReturnsAsync(true);
        var reviews = new Mock<IReviewService>();
        reviews.Setup(r => r.CreateAsync(1, "reader", It.IsAny<Review>())).ReturnsAsync(true);
        var controller = WithContext(CreateBooksController(catalog.Object, reviews.Object), "reader");

        await controller.CreateReview(1, new Review { Rating = 4, Comment = "Good" });

        reviews.Verify(r => r.CreateAsync(1, "reader", It.Is<Review>(review => review.UserId == "reader" && review.Rating == 4)), Times.Once);
    }

    [Fact]
    public async Task BookDetails_MissingIdOrBook_ReturnsNotFound()
    {
        var controller = WithContext(CreateBooksController(Mock.Of<IBookCatalogService>(), Mock.Of<IReviewService>()));

        Assert.IsType<NotFoundResult>(await controller.Details(null));
        Assert.IsType<NotFoundResult>(await controller.Details(42));
    }

    [Theory]
    [InlineData(RoleChangeStatus.UserNotFound, typeof(NotFoundResult))]
    [InlineData(RoleChangeStatus.InvalidRole, typeof(BadRequestResult))]
    [InlineData(RoleChangeStatus.Changed, typeof(RedirectToActionResult))]
    public async Task UpdateRole_MapsServiceResultToResponse(RoleChangeStatus status, Type expectedResult)
    {
        var roles = new Mock<IUserRoleService>();
        roles.Setup(r => r.ChangeRoleAsync("target", "Role", true, "admin")).ReturnsAsync(new RoleChangeResult(status, "done"));
        var controller = WithContext(new UsersController(CreateUserManager(), CreateRoleManager(), roles.Object), "admin");

        var result = await controller.UpdateRole("target", "Role", true);

        Assert.IsType(expectedResult, result);
    }

    [Theory]
    [InlineData(RoleChangeStatus.Changed, "Message")]
    [InlineData(RoleChangeStatus.Unchanged, "Message")]
    [InlineData(RoleChangeStatus.Rejected, "Error")]
    [InlineData(RoleChangeStatus.Failed, "Error")]
    public async Task DashboardRevoke_PutsResultInMessageOrError(RoleChangeStatus status, string tempDataKey)
    {
        var roles = new Mock<IUserRoleService>();
        roles.Setup(r => r.ChangeRoleAsync("target", AppRoles.Administrator, false, "admin")).ReturnsAsync(new RoleChangeResult(status, "text"));
        var controller = WithContext(new DashboardController(Mock.Of<IAdminDashboardService>(), roles.Object), "admin");

        Assert.IsType<RedirectToActionResult>(await controller.RevokeAdministratorRole("target"));

        Assert.Equal("text", controller.TempData[tempDataKey]);
        Assert.Single(controller.TempData);
    }

    private static BooksController CreateBooksController(IBookCatalogService catalog, IReviewService reviews) => new(
        catalog,
        Mock.Of<IBookCollectionService>(),
        reviews,
        Mock.Of<ILibraryStatisticsService>(),
        Mock.Of<IBookExportService>(),
        Mock.Of<IReadingProgressService>());

    private static T WithContext<T>(T controller, string? userId = null) where T : Controller
    {
        var httpContext = new DefaultHttpContext();
        if (userId != null)
            httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId) }, "Test"));
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>());
        return controller;
    }

    private static UserManager<ApplicationUser> CreateUserManager() =>
        new Mock<UserManager<ApplicationUser>>(Mock.Of<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!, null!, null!).Object;

    private static RoleManager<IdentityRole> CreateRoleManager() =>
        new Mock<RoleManager<IdentityRole>>(Mock.Of<IRoleStore<IdentityRole>>(), null!, null!, null!, null!).Object;
}
