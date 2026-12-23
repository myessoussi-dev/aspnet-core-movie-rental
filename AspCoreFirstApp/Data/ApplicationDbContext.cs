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

    // Model configuration (Fluent API).
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Default for a required relationship is Cascade: deleting a genre would delete its movies.
        // Restrict: the database refuses to delete a genre that still has movies.
        modelBuilder.Entity<Movie>()
            .HasOne(m => m.Genre)
            .WithMany(g => g.Movies)
            .HasForeignKey(m => m.GenreId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
