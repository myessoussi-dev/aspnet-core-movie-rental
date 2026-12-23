using AspCoreFirstApp.Models;
using MongoDB.Driver;

namespace AspCoreFirstApp.Repositories;

// Access to the reviews. No DbContext here: the MongoDB driver is used directly.
public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<Review> _reviews;

    // The collection does not have to exist: MongoDB creates it on the first insert.
    public ReviewRepository(IMongoDatabase database)
        => _reviews = database.GetCollection<Review>("reviews");

    // Called at startup. No migration tool: the code creates the index (no effect if it already exists).
    public Task EnsureIndexesAsync()
        => _reviews.Indexes.CreateOneAsync(
            new CreateIndexModel<Review>(Builders<Review>.IndexKeys.Ascending(r => r.MovieId)));

    // Find only describes the query (like IQueryable); ToListAsync sends it.
    // An ObjectId starts with its creation date: sorting by Id descending = newest first.
    public Task<List<Review>> GetByMovieAsync(int movieId)
        => _reviews.Find(r => r.MovieId == movieId)
            .SortByDescending(r => r.Id)
            .ToListAsync();

    // Computed by MongoDB, only the result is sent back:
    // SELECT AVG(rating) FROM reviews WHERE movieId = @movieId GROUP BY movieId
    public async Task<double?> GetAverageRatingAsync(int movieId)
    {
        var result = await _reviews.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Average = g.Average(r => r.Rating) })
            .FirstOrDefaultAsync();
        return result?.Average;   // null: no review for this movie
    }

    // Written immediately: no SaveChanges with the driver.
    public Task AddAsync(Review review) => _reviews.InsertOneAsync(review);
}
