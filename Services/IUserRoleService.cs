namespace BookNest.Services;

public enum RoleChangeStatus
{
    UserNotFound,
    InvalidRole,
    /// <summary>The user already had (or already lacked) the role; nothing was changed.</summary>
    Unchanged,
    /// <summary>The change was refused by a safety rule (own account, last administrator).</summary>
    Rejected,
    /// <summary>Identity reported an error while changing the role or refreshing the session.</summary>
    Failed,
    Changed
}

public sealed record RoleChangeResult(RoleChangeStatus Status, string Message = "")
{
    public bool IsError => Status is RoleChangeStatus.Rejected or RoleChangeStatus.Failed;
}

public interface IUserRoleService
{
    /// <param name="currentUserId">Id of the administrator performing the change.</param>
    Task<RoleChangeResult> ChangeRoleAsync(string userId, string roleName, bool addRole, string? currentUserId);
}
