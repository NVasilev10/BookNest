namespace BookNest.ViewModels
{
    public class AdminUserListViewModel
    {
        public required IReadOnlyList<AdminUserListItemViewModel> Users { get; init; }
        public int CurrentPage { get; init; }
        public int TotalPages { get; init; }
    }

    public class AdminUserListItemViewModel
    {
        public required string Id { get; init; }
        public string? UserName { get; init; }
        public string? Email { get; init; }
        public string? FirstName { get; init; }
        public string? LastName { get; init; }
    }

    public class ManageRolesViewModel
    {
        public required string UserId { get; init; }
        public string? UserName { get; init; }
        public required IReadOnlyList<RoleAssignmentViewModel> Roles { get; init; }
    }

    public class RoleAssignmentViewModel
    {
        public required string Name { get; init; }
        public bool IsAssigned { get; init; }
    }
}
