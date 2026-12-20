namespace AspCoreFirstApp.Models;

public class Movie
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // Foreign key: detected by convention ("<NavigationName>Id"). int = required (NOT NULL).
    public int GenreId { get; set; }

    // Navigation property: the related Genre (null unless loaded, e.g. with Include).
    public Genre? Genre { get; set; }
}
