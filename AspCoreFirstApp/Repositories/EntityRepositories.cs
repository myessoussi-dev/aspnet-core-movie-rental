using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Repositories;

// One line per entity: the constructor parameter links the entity to its database.
// The services only see IGenericRepository<Genre>, IGenericRepository<Customer>...

// CinemaDb
public class GenreRepository(ApplicationDbContext context) : GenericRepository<Genre>(context);

// RentalDb
public class CustomerRepository(RentalDbContext context) : GenericRepository<Customer>(context);
public class MembershipTypeRepository(RentalDbContext context) : GenericRepository<MembershipType>(context);
public class RentalRepository(RentalDbContext context) : GenericRepository<Rental>(context);
