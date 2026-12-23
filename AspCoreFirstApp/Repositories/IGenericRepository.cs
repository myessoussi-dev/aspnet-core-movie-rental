using System.Linq.Expressions;

namespace AspCoreFirstApp.Repositories;

// Data access shared by all the EF Core entities (Spring Data: JpaRepository<T, ID>).
public interface IGenericRepository<T> where T : class
{
    Task<List<T>> GetAllAsync();
    Task<T?> GetByIdAsync(object id);

    // Expression, not Func: EF needs the code of the lambda to translate it to SQL.
    // With a Func, the whole table would be loaded and filtered in memory.
    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate);

    Task AddAsync(T entity);
    void Update(T entity);
    void Remove(T entity);

    // Starting point of the LINQ queries written in the services. Nothing is sent to the database yet.
    IQueryable<T> Query();
}
