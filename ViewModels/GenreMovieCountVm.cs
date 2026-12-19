namespace TP2.ViewModels;

public class MovieListItemVm
{
    public string Name { get; set; } = "";
    public string GenreName { get; set; } = "";
    public bool IsAvailable { get; set; }
}

public class GenreMovieCountVm
{
    public Guid GenreId { get; set; }
    public string GenreName { get; set; } = "";
    public int MovieCount { get; set; }
}

public class RentalSummaryVm
{
    public int RentalId { get; set; }
    public int MovieId { get; set; }
    public DateTime RentedAt { get; set; }
}

public class MostRentedMovieVm
{
    public int MovieId { get; set; }
    public string Title { get; set; } = "";
    public int RentalCount { get; set; }
}