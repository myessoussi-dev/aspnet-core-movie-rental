using AspCoreFirstApp.Models;
using MongoDB.Driver;

namespace AspCoreFirstApp.Services;

// Access to the reviews. No DbContext here: the MongoDB driver is used directly.
public class ReviewService
{
    private readonly IMongoCollection<Review> _reviews;

    // The collection does not have to exist: MongoDB creates it on the first insert.
    public ReviewService(IMongoDatabase database)
        => _reviews = database.GetCollection<Review>("reviews");

    // Find only describes the query (like IQueryable); ToListAsync sends it.
    public Task<List<Review>> GetByMovieAsync(int movieId)
        => _reviews.Find(r => r.MovieId == movieId).ToListAsync();
}
