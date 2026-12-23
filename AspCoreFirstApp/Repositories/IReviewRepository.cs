using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.Repositories;

// Does not extend IGenericRepository<T> (question Q3): MongoDB has no DbContext, no change tracker and
// no SaveChanges. Update and Remove "wait for the commit" in EF, which means nothing here.
public interface IReviewRepository
{
    Task EnsureIndexesAsync();
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task<double?> GetAverageRatingAsync(int movieId);
    Task AddAsync(Review review);   // written immediately
}
