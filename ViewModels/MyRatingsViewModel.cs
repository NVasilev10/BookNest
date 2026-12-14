using BookNest.Models;

namespace BookNest.ViewModels
{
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
