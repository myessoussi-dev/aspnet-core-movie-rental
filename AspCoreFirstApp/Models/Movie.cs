using System.ComponentModel.DataAnnotations;

namespace AspCoreFirstApp.Models;

public class Movie
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Le nom doit contenir entre {2} et {1} caractères.")]
    public string Name { get; set; } = string.Empty;

    // Foreign key: detected by convention ("<NavigationName>Id"). Guid = required (NOT NULL).
    [Required(ErrorMessage = "Le genre est obligatoire.")]
    public Guid GenreId { get; set; }

    // Navigation property: the related Genre (null unless loaded, e.g. with Include).
    public Genre? Genre { get; set; }

    // false while the movie is rented. "= true" only applies to objects created in C#, not to existing rows.
    public bool IsAvailable { get; set; } = true;

    // Optimistic concurrency (JPA: @Version). SQL Server changes this value at every UPDATE of the row;
    // EF adds "AND Version = <value read>" to each UPDATE/DELETE and throws if no row matches.
    [Timestamp]
    public byte[] Version { get; set; } = [];
}
