using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Repositories;

public class MovieRepository(ApplicationDbContext context) : GenericRepository<Movie>(context), IMovieRepository
{
    public Task<List<Movie>> GetByGenreAsync(Guid genreId)
        => Set.AsNoTracking().Include(m => m.Genre).Where(m => m.GenreId == genreId).ToListAsync();

    public Task<List<Movie>> GetAvailableAsync()
        => Set.AsNoTracking().Include(m => m.Genre).Where(m => m.IsAvailable).ToListAsync();
}
