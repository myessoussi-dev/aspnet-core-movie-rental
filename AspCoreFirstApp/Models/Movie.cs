namespace AspCoreFirstApp.Models;

public class Movie
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // Foreign key: detected by convention ("<NavigationName>Id"). Guid = required (NOT NULL).
    public Guid GenreId { get; set; }

    // Navigation property: the related Genre (null unless loaded, e.g. with Include).
    public Genre? Genre { get; set; }

    // false while the movie is rented. "= true" only applies to objects created in C#, not to existing rows.
    public bool IsAvailable { get; set; } = true;
}
