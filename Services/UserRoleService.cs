using BookNest.Models;
using Microsoft.AspNetCore.Identity;

namespace BookNest.Services;

public sealed class UserRoleService : IUserRoleService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserRoleService(UserManager<ApplicationUser> userManager) => _userManager = userManager;

    public async Task<RoleChangeResult> ChangeRoleAsync(string userId, string roleName, bool addRole, string? currentUserId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
            return new(RoleChangeStatus.UserNotFound);
        if (!AppRoles.IsKnown(roleName))
            return new(RoleChangeStatus.InvalidRole);

        if (addRole == await _userManager.IsInRoleAsync(user, roleName))
        {
            return new(RoleChangeStatus.Unchanged, addRole
                ? $"{user.UserName} вече има ролята {roleName}."
                : $"{user.UserName} няма ролята {roleName} за премахване.");
        }

        if (!addRole && roleName == AppRoles.Administrator)
        {
            if (user.Id == currentUserId)
                return new(RoleChangeStatus.Rejected, "Не можете да премахнете администраторската роля от собствения си акаунт.");

            var administrators = await _userManager.GetUsersInRoleAsync(AppRoles.Administrator);
            if (administrators.Count <= 1)
                return new(RoleChangeStatus.Rejected, "Не може да бъде премахната ролята на последния администратор.");
        }

        var result = addRole
            ? await _userManager.AddToRoleAsync(user, roleName)
            : await _userManager.RemoveFromRoleAsync(user, roleName);
        if (!result.Succeeded)
            return new(RoleChangeStatus.Failed, JoinErrors(result));

        var roleMessage = addRole
            ? $"Ролята {roleName} е добавена на {user.UserName}."
            : $"Ролята {roleName} е премахната от {user.UserName}.";

        // Invalidate the user's existing cookies so the new roles take effect on next sign-in.
        var stampResult = await _userManager.UpdateSecurityStampAsync(user);
        if (!stampResult.Succeeded)
            return new(RoleChangeStatus.Failed, $"{roleMessage} Неуспешно обновяване на сесията: {JoinErrors(stampResult)}");

        return new(RoleChangeStatus.Changed, $"{roleMessage} Потребителят трябва да влезе отново, за да се приложат промените.");
    }

    private static string JoinErrors(IdentityResult result) =>
        string.Join(" ", result.Errors.Select(error => error.Description));
}
