namespace AspCoreFirstApp.Models;

public class Genre
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // Inverse navigation: all movies of this genre (one-to-many).
    public ICollection<Movie> Movies { get; set; } = new List<Movie>();
}
