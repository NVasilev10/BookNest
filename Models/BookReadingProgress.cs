using System.ComponentModel.DataAnnotations;

namespace BookNest.Models;

public class BookReadingProgress
{
    public string UserId { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public ReadingStatus Status { get; set; }
    public int PagesRead { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? FinishDate { get; set; }
}
