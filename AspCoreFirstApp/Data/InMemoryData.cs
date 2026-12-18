using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Data;

// Static in-memory data (no database in TP1).
// 'static' = one shared copy for the whole app, since controllers are recreated on every request.
public static class InMemoryData
{
    public static readonly List<Movie> Movies = new()
    {
        new Movie { Id = 1, Name = "Inception" },
        new Movie { Id = 2, Name = "The Matrix" },
        new Movie { Id = 3, Name = "Interstellar" },
        new Movie { Id = 4, Name = "Blade Runner 2049" },
    };

    public static readonly List<Customer> Customers = new()
    {
        new Customer { Id = 1, Name = "Amal Ben Salah" },
        new Customer { Id = 2, Name = "Youssef Trabelsi" },
        new Customer { Id = 3, Name = "Sarra Gharbi" },
    };

    // Who booked which movie: (MovieId, CustomerId) pairs.
    public static readonly List<(int MovieId, int CustomerId)> Reservations = new()
    {
        (1, 1), (1, 2), (1, 3),
        (2, 2),
        (3, 1), (3, 3),
    };
}
