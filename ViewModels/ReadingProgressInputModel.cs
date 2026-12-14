using System.ComponentModel.DataAnnotations;
using BookNest.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace BookNest.ViewModels;

public class ReadingProgressInputModel
{
    [BindRequired]
    [EnumDataType(typeof(ReadingStatus))]
    public ReadingStatus Status { get; set; }

    [BindRequired]
    [Range(0, 10000)]
    public int PagesRead { get; set; }

    [DataType(DataType.Date)]
    public DateTime? StartDate { get; set; }

    [DataType(DataType.Date)]
    public DateTime? FinishDate { get; set; }
}
