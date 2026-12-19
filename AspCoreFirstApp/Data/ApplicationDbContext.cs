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
        // Explicit Ids are required: EF uses them to UPDATE/DELETE these rows in later migrations.
        modelBuilder.Entity<Genre>().HasData(
            new Genre { Id = 1, Name = "Action" },
            new Genre { Id = 2, Name = "Drame" },
            new Genre { Id = 3, Name = "Comédie" });

        // Same Ids as the TP1 in-memory movies, so /Customer/ByMovie/{id} stays consistent.
        modelBuilder.Entity<Movie>().HasData(
            new Movie { Id = 1, Name = "Inception" },
            new Movie { Id = 2, Name = "The Matrix" },
            new Movie { Id = 3, Name = "Interstellar" },
            new Movie { Id = 4, Name = "Blade Runner 2049" });
    }
}
