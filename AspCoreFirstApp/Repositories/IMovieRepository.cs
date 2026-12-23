using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Repositories;

public interface IMovieRepository : IGenericRepository<Movie>
{
    // Both load the Genre in the same query (eager loading).
    Task<List<Movie>> GetByGenreAsync(Guid genreId);
    Task<List<Movie>> GetAvailableAsync();
}
