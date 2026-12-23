using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Repositories;

// Abstract: the container cannot choose between the two DbContexts, so each entity has a subclass
// that names its own context (see EntityRepositories.cs and question Q1).
// No SaveChanges here: the service decides when to commit (question Q2).
public abstract class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly DbSet<T> Set;

    protected GenericRepository(DbContext context) => Set = context.Set<T>();

    public Task<List<T>> GetAllAsync() => Set.AsNoTracking().ToListAsync();

    // Tracked: used to load an entity before changing it.
    public async Task<T?> GetByIdAsync(object id) => await Set.FindAsync(id);

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate)
        => Set.AsNoTracking().Where(predicate).ToListAsync();

    public async Task AddAsync(T entity) => await Set.AddAsync(entity);
    public void Update(T entity) => Set.Update(entity);
    public void Remove(T entity) => Set.Remove(entity);

    public IQueryable<T> Query() => Set.AsNoTracking();
}
