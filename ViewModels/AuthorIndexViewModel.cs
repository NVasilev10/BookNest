namespace BookNest.ViewModels;

public sealed class AuthorIndexViewModel
{
    public IReadOnlyList<AuthorListItemViewModel> Authors { get; init; } = Array.Empty<AuthorListItemViewModel>();
    public string? SearchString { get; init; }
}

public sealed class AuthorListItemViewModel
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Biography { get; init; }
    public int BookCount { get; init; }
}
