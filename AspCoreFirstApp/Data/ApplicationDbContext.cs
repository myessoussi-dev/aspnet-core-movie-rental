using System.Text.Json;
using AspCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Data;

// Catalog context: the gateway between the C# entities and the CinemaDb database.
public class ApplicationDbContext : DbContext
{
    // The options (provider + connection string) come from AddDbContext in Program.cs.
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    // One DbSet per table.
    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();

    // Model configuration (Fluent API) and seed data.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Default for a required relationship is Cascade: deleting a genre would delete its movies.
        // Restrict: the database refuses to delete a genre that still has movies.
        modelBuilder.Entity<Movie>()
            .HasOne(m => m.Genre)
            .WithMany(g => g.Movies)
            .HasForeignKey(m => m.GenreId)
            .OnDelete(DeleteBehavior.Restrict);

        // Genres come from a JSON file. Its content is frozen in the migration:
        // after a change in the file, a new migration is needed.
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
        var genres = JsonSerializer.Deserialize<List<Genre>>(File.ReadAllText(path)) ?? new List<Genre>();
        modelBuilder.Entity<Genre>().HasData(genres);

        // Fixed Guids, identical to genres.json: Guid.NewGuid() would change the model at every run.
        var action = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285");
        var scienceFiction = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");

        // Only the foreign key (GenreId) is set, never the navigation property (Genre).
        modelBuilder.Entity<Movie>().HasData(
            new Movie { Id = 1, Name = "Inception", GenreId = scienceFiction, IsAvailable = true },
            new Movie { Id = 2, Name = "Gladiator", GenreId = action, IsAvailable = true },
            new Movie { Id = 3, Name = "Interstellar", GenreId = scienceFiction, IsAvailable = true });
    }
}
