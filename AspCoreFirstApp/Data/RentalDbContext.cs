using AspCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Data;

// Rental context: its own database (RentalDb) and its own migrations (Migrations/Rental).
public class RentalDbContext : DbContext
{
    // The generic DbContextOptions<RentalDbContext> tells the DI container which options to inject:
    // each context receives its own connection string.
    public RentalDbContext(DbContextOptions<RentalDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Rental> Rentals => Set<Rental>();

    // Tables are created in the "rental" schema instead of "dbo": rental.Customers, rental.Rentals.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.HasDefaultSchema("rental");
}
