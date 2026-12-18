using System.ComponentModel.DataAnnotations;

namespace BookNest.ViewModels
{
    public class ProfileViewModel
    {
        public required string UserName { get; init; }
        public string? Email { get; init; }
        public string? FirstName { get; init; }
        public string? LastName { get; init; }
        public DateTime MemberSince { get; init; }
        public required IReadOnlyList<string> Roles { get; init; }

        public int FavoritesCount { get; init; }
        public int ReviewsCount { get; init; }
        public double AverageGivenRating { get; init; }
        public int CollectionsCount { get; init; }
        public int WantToReadCount { get; init; }
        public int ReadingCount { get; init; }
        public int FinishedCount { get; init; }
        public int TotalPagesRead { get; init; }

        public required IReadOnlyList<ProfileReadingItemViewModel> CurrentlyReading { get; init; }
        public required IReadOnlyList<ProfileReviewItemViewModel> RecentReviews { get; init; }

        public string DisplayName =>
            string.IsNullOrWhiteSpace($"{FirstName} {LastName}") ? UserName : $"{FirstName} {LastName}".Trim();

        public string Initial => DisplayName.Length > 0 ? DisplayName[..1].ToUpperInvariant() : "?";
    }

    public class ProfileReadingItemViewModel
    {
        public int BookId { get; init; }
        public required string Title { get; init; }
        public int PagesRead { get; init; }
        public int? TotalPages { get; init; }

        public int ProgressPercentage => TotalPages is > 0 ? Math.Min(100, PagesRead * 100 / TotalPages.Value) : 0;
    }

    public class ProfileReviewItemViewModel
    {
        public int BookId { get; init; }
        public required string BookTitle { get; init; }
        public int Rating { get; init; }
        public string? Comment { get; init; }
        public DateTime CreatedDate { get; init; }
        public bool IsApproved { get; init; }
    }

    public class EditProfileViewModel
    {
        [Required(ErrorMessage = "Имейлът е задължителен.")]
        [EmailAddress(ErrorMessage = "Невалиден имейл адрес.")]
        [Display(Name = "Имейл")]
        public string Email { get; set; } = null!;

        [StringLength(50, ErrorMessage = "Името може да е най-много 50 знака.")]
        [Display(Name = "Име")]
        public string? FirstName { get; set; }

        [StringLength(50, ErrorMessage = "Фамилията може да е най-много 50 знака.")]
        [Display(Name = "Фамилия")]
        public string? LastName { get; set; }
    }

    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Въведете текущата парола.")]
        [DataType(DataType.Password)]
        [Display(Name = "Текуща парола")]
        public string CurrentPassword { get; set; } = null!;

        [Required(ErrorMessage = "Въведете нова парола.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Паролата трябва да е поне 6 знака.")]
        [DataType(DataType.Password)]
        [Display(Name = "Нова парола")]
        public string NewPassword { get; set; } = null!;

        [DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "Паролите не съвпадат.")]
        [Display(Name = "Потвърди новата парола")]
        public string ConfirmPassword { get; set; } = null!;
    }
}
