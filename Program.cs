using BookNest.Data;
using BookNest.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using BookNest.Services;

var appInstanceId = Guid.NewGuid().ToString("N");
var builder = WebApplication.CreateBuilder(args);

// Configure the URLs
builder.WebHost.UseUrls("https://localhost:7281", "http://localhost:5112");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Add Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;

    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.Events.OnSigningIn = context =>
    {
        if (!context.Properties.IsPersistent)
        {
            context.Properties.Items["BookNestAppInstance"] = appInstanceId;
        }
        return Task.CompletedTask;
    };
    options.Events.OnValidatePrincipal = async context =>
    {
        if (!context.Properties.IsPersistent &&
            (!context.Properties.Items.TryGetValue("BookNestAppInstance", out var instanceId) || instanceId != appInstanceId))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            return;
        }

        await SecurityStampValidator.ValidatePrincipalAsync(context);
    };
});

// Add services to the container.
builder.Services.AddScoped<IBookCatalogService, BookCatalogService>();
builder.Services.AddScoped<IBookCollectionService, BookCollectionService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<ILibraryStatisticsService, LibraryStatisticsService>();
builder.Services.AddScoped<IBookExportService, BookExportService>();
builder.Services.AddScoped<ICatalogManagementService, CatalogManagementService>();
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
builder.Services.AddScoped<IReadingProgressService, ReadingProgressService>();
builder.Services.AddScoped<IUserRoleService, UserRoleService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

// Seed database with initial data
try 
{
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        // Apply migrations
        dbContext.Database.Migrate();

        // Seed Roles
        var roles = AppRoles.All;
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded)
                    throw new InvalidOperationException($"Failed to create role {role}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }

        var bootstrapEmail = builder.Configuration["BootstrapAdmin:Email"];
        var bootstrapPassword = builder.Configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(bootstrapEmail) != string.IsNullOrWhiteSpace(bootstrapPassword))
            throw new InvalidOperationException("Both BootstrapAdmin:Email and BootstrapAdmin:Password must be configured together.");

        if (!string.IsNullOrWhiteSpace(bootstrapEmail) && !string.IsNullOrWhiteSpace(bootstrapPassword))
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var adminUser = await userManager.FindByEmailAsync(bootstrapEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser { UserName = bootstrapEmail, Email = bootstrapEmail };
                var createResult = await userManager.CreateAsync(adminUser, bootstrapPassword);
                if (!createResult.Succeeded)
                    throw new InvalidOperationException($"Failed to create the configured administrator: {string.Join(", ", createResult.Errors.Select(e => e.Description))}");
            }

            if (!await userManager.IsInRoleAsync(adminUser, AppRoles.Administrator))
            {
                var roleResult = await userManager.AddToRoleAsync(adminUser, AppRoles.Administrator);
                if (!roleResult.Succeeded)
                    throw new InvalidOperationException($"Failed to grant the Administrator role: {string.Join(", ", roleResult.Errors.Select(e => e.Description))}");
            }
        }

        var seedSampleBooks = !dbContext.Books.Any();
        await using var catalogTransaction = await dbContext.Database.BeginTransactionAsync();

        // Seed Authors
        if (!dbContext.Authors.Any())
        {
            var authors = new List<Author>
            {
                new Author 
                { 
                    Name = "Harper Lee", 
                    Biography = "American novelist best known for To Kill a Mockingbird" 
                },
                new Author 
                { 
                    Name = "J.K. Rowling", 
                    Biography = "British author of the Harry Potter series" 
                },
                new Author 
                { 
                    Name = "George Orwell", 
                    Biography = "English novelist and critic" 
                },
                new Author 
                { 
                    Name = "Jane Austen", 
                    Biography = "English novelist known for romantic fiction" 
                },
                new Author 
                { 
                    Name = "Stephen King", 
                    Biography = "American bestselling author of horror and thriller novels" 
                }
            };
            dbContext.Authors.AddRange(authors);
            dbContext.SaveChanges();
        }

        // Seed Categories
        if (!dbContext.Categories.Any())
        {
            var categories = new List<Category>
            {
                new Category 
                { 
                    Name = "Fiction", 
                    Description = "Fictional stories and novels" 
                },
                new Category 
                { 
                    Name = "Mystery", 
                    Description = "Mystery and detective stories" 
                },
                new Category 
                { 
                    Name = "Fantasy", 
                    Description = "Fantasy and magical worlds" 
                },
                new Category 
                { 
                    Name = "Romance", 
                    Description = "Romantic stories" 
                },
                new Category 
                { 
                    Name = "Science Fiction", 
                    Description = "Science fiction and futuristic stories" 
                },
                new Category 
                { 
                    Name = "Horror", 
                    Description = "Scary and horror stories" 
                }
            };
            dbContext.Categories.AddRange(categories);
            dbContext.SaveChanges();
        }

        if (seedSampleBooks)
        {
            var authors = await dbContext.Authors.OrderBy(author => author.Id).ToListAsync();
            var categories = await dbContext.Categories.OrderBy(category => category.Id).ToListAsync();
            int FindAuthorId(string name) => authors.FirstOrDefault(author => author.Name == name)?.Id ?? authors[0].Id;
            int FindCategoryId(string name) => categories.FirstOrDefault(category => category.Name == name)?.Id ?? categories[0].Id;

            dbContext.Books.AddRange(
                new Book { Title = "To Kill a Mockingbird", PublishedYear = 1960, AuthorId = FindAuthorId("Harper Lee"), CategoryId = FindCategoryId("Fiction") },
                new Book { Title = "1984", PublishedYear = 1949, AuthorId = FindAuthorId("George Orwell"), CategoryId = FindCategoryId("Science Fiction") },
                new Book { Title = "Pride and Prejudice", PublishedYear = 1813, AuthorId = FindAuthorId("Jane Austen"), CategoryId = FindCategoryId("Romance") });
            await dbContext.SaveChangesAsync();
        }
        await catalogTransaction.CommitAsync();
    }
}
catch (Exception ex)
{
    app.Logger.LogError(ex, "Database migration or seeding failed");
    throw;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error/500");
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/error/{0}");

app.UseHttpsRedirection();
app.UseRouting();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages();

app.MapControllerRoute(
    name: "areaRoute",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();