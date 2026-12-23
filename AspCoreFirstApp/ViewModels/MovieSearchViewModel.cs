using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.ViewModels;

public class MovieSearchViewModel
{
    public string? Keyword { get; set; }
    public Guid? GenreId { get; set; }
    public bool OnlyAvailable { get; set; }
    public SelectList? Genres { get; set; }
    public List<MovieListItemVm> Results { get; set; } = new();
}
