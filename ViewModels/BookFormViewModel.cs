using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BookNest.ViewModels;

public sealed class BookFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Заглавието е задължително.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Заглавието трябва да е между 3 и 150 знака.")]
    [Display(Name = "Заглавие")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Описанието не може да превишава 2000 знака.")]
    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Година на издаване е задължителна.")]
    [Range(1000, 2100, ErrorMessage = "Годината на издаване трябва да е между 1000 и 2100.")]
    [Display(Name = "Година на издаване")]
    public int? PublishedYear { get; set; }

    [Url(ErrorMessage = "Невалиден URL адрес.")]
    [Display(Name = "Изображение URL")]
    public string? ImageUrl { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Изберете автор.")]
    [Display(Name = "Автор")]
    public int AuthorId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Изберете категория.")]
    [Display(Name = "Категория")]
    public int CategoryId { get; set; }

    [Display(Name = "Общо страни")]
    [Range(1, 10000, ErrorMessage = "Броят на страниците трябва да е между 1 и 10000.")]
    public int? TotalPages { get; set; }

    [ValidateNever]
    public IEnumerable<SelectListItem> Authors { get; set; } = Array.Empty<SelectListItem>();

    [ValidateNever]
    public IEnumerable<SelectListItem> Categories { get; set; } = Array.Empty<SelectListItem>();
}
