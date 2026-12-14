namespace BookNest.ViewModels;

public sealed class BookCardViewModel
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? ImageUrl { get; init; }
    public string? AuthorName { get; init; }
    public string? CategoryName { get; init; }
}

public sealed class HomeViewModel
{
    public int BooksCount { get; init; }
    public int FavoritesCount { get; init; }
    public int AuthorsCount { get; init; }
    public int CategoriesCount { get; init; }
    public int BooksReading { get; init; }
    public int BooksFinished { get; init; }
    public int BooksWantToRead { get; init; }
    public int TotalPagesRead { get; init; }
    public HashSet<int> FavoriteBookIds { get; init; } = new();
    public List<BookCardViewModel> RecentBooks { get; init; } = new();
    public List<BookCardViewModel> FavoriteBooks { get; init; } = new();
}

public sealed class PopularCatalogItemViewModel
{
    public string Name { get; init; } = string.Empty;
    public string? Description { get; init; }
    public int BookCount { get; init; }
}

public sealed class RatedBookViewModel
{
    public int Id { get; init; }
    public string Title { get; init; } = string.Empty;
    public string AuthorName { get; init; } = string.Empty;
    public double AverageRating { get; init; }
    public int ReviewCount { get; init; }
}

public sealed class BookStatisticsViewModel
{
    public int TotalBooks { get; init; }
    public int TotalAuthors { get; init; }
    public int TotalCategories { get; init; }
    public int TotalFavorites { get; init; }
    public int TotalReviews { get; init; }
    public double AverageRating { get; init; }
    public List<PopularCatalogItemViewModel> PopularAuthors { get; init; } = new();
    public List<PopularCatalogItemViewModel> PopularCategories { get; init; } = new();
    public List<RatedBookViewModel> TopRatedBooks { get; init; } = new();
}
