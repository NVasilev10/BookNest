using BookNest.Models;

namespace BookNest.ViewModels
{
    public class MyRatingsPageViewModel
    {
        public required IReadOnlyList<MyRatingsViewModel> Ratings { get; init; }
        public string SortBy { get; init; } = "recent";
    }

    public class MyRatingsViewModel
    {
        public Book Book { get; set; } = null!;
        public int MyRating { get; set; }
        public double AverageRating { get; set; }
        public int TotalReviews { get; set; }
        public string? MyComment { get; set; }
        public DateTime MyRatingDate { get; set; }
    }
}
