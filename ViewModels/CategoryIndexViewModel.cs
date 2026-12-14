namespace BookNest.ViewModels;

public sealed class CategoryIndexViewModel
{
    public IReadOnlyList<CategoryListItemViewModel> Categories { get; init; } = Array.Empty<CategoryListItemViewModel>();
    public string? SearchString { get; init; }
}

public sealed class CategoryListItemViewModel
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public int BookCount { get; init; }
}
