using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.ViewModels;

// One page of movies + everything the view needs to build the sort and pagination links.
// Hand-made equivalent of Spring Data's Page<Movie>.
public class MovieIndexViewModel
{
    public List<Movie> Movies { get; set; } = new();
    public string? SortOrder { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }

    // Computed properties: no setter, evaluated at each read.
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    // Sort value for a column header link: a click on the column already sorted ascending reverses it.
    public string NextSort(string column) => SortOrder == column ? $"{column}_desc" : column;

    // Arrow displayed next to the active column.
    public string Arrow(string column) =>
        SortOrder == column ? "▲" : SortOrder == $"{column}_desc" ? "▼" : "";
}
