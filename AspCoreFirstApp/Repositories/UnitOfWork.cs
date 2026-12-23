using AspCoreFirstApp.Data;

namespace AspCoreFirstApp.Repositories;

// One unit of work per database: a single SaveChanges commits everything the repositories
// of this database have changed. Two databases = two commits, hence two interfaces.
public interface ICatalogUnitOfWork
{
    Task<int> SaveChangesAsync();
}

public interface IRentalUnitOfWork
{
    Task<int> SaveChangesAsync();
}

public class CatalogUnitOfWork(ApplicationDbContext context) : ICatalogUnitOfWork
{
    public Task<int> SaveChangesAsync() => context.SaveChangesAsync();
}

public class RentalUnitOfWork(RentalDbContext context) : IRentalUnitOfWork
{
    public Task<int> SaveChangesAsync() => context.SaveChangesAsync();
}
