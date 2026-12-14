using System.ComponentModel.DataAnnotations;

namespace BookNest.ViewModels;

public sealed class AuthorFormViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Biography { get; set; }
}
