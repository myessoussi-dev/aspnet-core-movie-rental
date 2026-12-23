namespace AspCoreFirstApp.ViewModels;

// Results of the LINQ queries (projections): the entities are never exposed.
public record MovieListItemVm(string Name, string GenreName, bool IsAvailable);
public record GenreCountVm(string GenreName, int MovieCount);
public record MovieRentalCountVm(string MovieName, int RentalCount);
public record RentalHistoryItemVm(int RentalId, string MovieName, DateTime RentedAt);

// One page of results, for any type.
public record PagedResult<T>(List<T> Items, int Page, int PageSize, int TotalPages);

// The LINQ page (/Linq): one property per query of the TP.
public class LinqDemoViewModel
{
    public string GenreName { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public List<MovieListItemVm> ByGenreName { get; set; } = new();
    public List<MovieListItemVm> AllOrdered { get; set; } = new();
    public List<MovieListItemVm> ByGenreId { get; set; } = new();
    public PagedResult<MovieListItemVm> AvailableByGenre { get; set; } = new(new(), 1, 5, 1);
    public List<MovieListItemVm> MovieList { get; set; } = new();
    public List<GenreCountVm> CountByGenre { get; set; } = new();
    public List<MovieListItemVm> Search { get; set; } = new();
    public bool CanDeleteGenre { get; set; }
    public List<RentalHistoryItemVm> LastRentals { get; set; } = new();
    public List<MovieRentalCountVm> MostRented { get; set; } = new();
    public List<MovieListItemVm> NeverRented { get; set; } = new();
    public double AverageRentals { get; set; }
}
