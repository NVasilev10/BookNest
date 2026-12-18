using BookNest.Data;
using BookNest.Models;
using BookNest.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BookNest.Tests;

public class UserRoleServiceTests
{
    [Fact]
    public async Task ChangeRole_AddsAndRemovesRole_AndRefreshesSecurityStamp()
    {
        await using var provider = await CreateProviderAsync();
        var (userManager, service) = Resolve(provider);
        var admin = await CreateUserAsync(userManager, "admin", AppRoles.Administrator);
        var user = await CreateUserAsync(userManager, "reader");
        var stampBefore = user.SecurityStamp;

        var granted = await service.ChangeRoleAsync(user.Id, AppRoles.Administrator, addRole: true, admin.Id);
        Assert.Equal(RoleChangeStatus.Changed, granted.Status);
        Assert.False(granted.IsError);
        Assert.True(await userManager.IsInRoleAsync(user, AppRoles.Administrator));
        Assert.NotEqual(stampBefore, (await userManager.FindByIdAsync(user.Id))!.SecurityStamp);

        var unchanged = await service.ChangeRoleAsync(user.Id, AppRoles.Administrator, addRole: true, admin.Id);
        Assert.Equal(RoleChangeStatus.Unchanged, unchanged.Status);

        var revoked = await service.ChangeRoleAsync(user.Id, AppRoles.Administrator, addRole: false, admin.Id);
        Assert.Equal(RoleChangeStatus.Changed, revoked.Status);
        Assert.False(await userManager.IsInRoleAsync(user, AppRoles.Administrator));
    }

    [Fact]
    public async Task ChangeRole_RejectsUnsafeOrInvalidRequests()
    {
        await using var provider = await CreateProviderAsync();
        var (userManager, service) = Resolve(provider);
        var admin = await CreateUserAsync(userManager, "admin", AppRoles.Administrator);
        var otherAdmin = await CreateUserAsync(userManager, "admin2", AppRoles.Administrator);

        var own = await service.ChangeRoleAsync(admin.Id, AppRoles.Administrator, addRole: false, admin.Id);
        Assert.Equal(RoleChangeStatus.Rejected, own.Status);
        Assert.True(own.IsError);

        // Removing one of two administrators is allowed; removing the last one is not.
        Assert.Equal(RoleChangeStatus.Changed,
            (await service.ChangeRoleAsync(otherAdmin.Id, AppRoles.Administrator, addRole: false, admin.Id)).Status);
        Assert.Equal(RoleChangeStatus.Rejected,
            (await service.ChangeRoleAsync(admin.Id, AppRoles.Administrator, addRole: false, otherAdmin.Id)).Status);
        Assert.True(await userManager.IsInRoleAsync(admin, AppRoles.Administrator));

        Assert.Equal(RoleChangeStatus.UserNotFound,
            (await service.ChangeRoleAsync("missing", AppRoles.User, addRole: true, admin.Id)).Status);
        Assert.Equal(RoleChangeStatus.InvalidRole,
            (await service.ChangeRoleAsync(admin.Id, "SuperUser", addRole: true, admin.Id)).Status);
    }

    private static async Task<ServiceProvider> CreateProviderAsync()
    {
        var services = new ServiceCollection();
        var databaseName = Guid.NewGuid().ToString();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseInMemoryDatabase(databaseName));
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                // Same password rules as Program.cs.
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 6;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        services.AddScoped<IUserRoleService, UserRoleService>();
        var provider = services.BuildServiceProvider();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AppRoles.All)
            await roleManager.CreateAsync(new IdentityRole(role));
        return provider;
    }

    private static (UserManager<ApplicationUser>, IUserRoleService) Resolve(IServiceProvider provider) =>
        (provider.GetRequiredService<UserManager<ApplicationUser>>(), provider.GetRequiredService<IUserRoleService>());

    private static async Task<ApplicationUser> CreateUserAsync(UserManager<ApplicationUser> userManager, string name, params string[] roles)
    {
        var user = new ApplicationUser { UserName = name, Email = $"{name}@example.test" };
        Assert.True((await userManager.CreateAsync(user, "password1")).Succeeded);
        foreach (var role in roles)
            Assert.True((await userManager.AddToRoleAsync(user, role)).Succeeded);
        return user;
    }
}
