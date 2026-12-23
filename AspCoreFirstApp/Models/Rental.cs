namespace AspCoreFirstApp.Models;

public class Rental
{
    public int Id { get; set; }

    // LOGICAL reference to a Movie stored in the other database (CinemaDb):
    // no navigation property and no foreign key, so the code must check that the movie exists.
    public int MovieId { get; set; }

    // Same database: real relationship, EF creates a foreign key to Customers.
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public DateTime RentedAt { get; set; }
}
