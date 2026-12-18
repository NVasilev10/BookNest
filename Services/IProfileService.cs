using BookNest.ViewModels;

namespace BookNest.Services;

public sealed record ProfileUpdateResult(bool Succeeded, IReadOnlyList<string> Errors)
{
    public static ProfileUpdateResult Success { get; } = new(true, Array.Empty<string>());
    public static ProfileUpdateResult Failure(params string[] errors) => new(false, errors);
}

public interface IProfileService
{
    Task<ProfileViewModel?> GetProfileAsync(string userId);
    Task<EditProfileViewModel?> GetEditModelAsync(string userId);
    Task<ProfileUpdateResult> UpdateProfileAsync(string userId, EditProfileViewModel model);
}
