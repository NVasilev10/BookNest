namespace BookNest.Models
{
    public static class AppRoles
    {
        public const string User = "User";
        public const string Administrator = "Administrator";

        public static readonly IReadOnlyList<string> All = new[] { User, Administrator };

        public static bool IsKnown(string? roleName) => roleName is User or Administrator;
    }
}
