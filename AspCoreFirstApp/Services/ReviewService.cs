using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModels;

namespace AspCoreFirstApp.Services;

public interface IReviewService
{
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task<double?> GetAverageRatingAsync(int movieId);
    Task AddAsync(int movieId, ReviewFormModel form);
}

public class ReviewService(IReviewRepository reviews) : IReviewService
{
    public Task<List<Review>> GetByMovieAsync(int movieId) => reviews.GetByMovieAsync(movieId);

    public Task<double?> GetAverageRatingAsync(int movieId) => reviews.GetAverageRatingAsync(movieId);

    public Task AddAsync(int movieId, ReviewFormModel form) => reviews.AddAsync(new Review
    {
        MovieId = movieId,
        Rating = form.Rating!.Value,   // not null: checked by [Required]
        Comment = string.IsNullOrWhiteSpace(form.Comment) ? null : form.Comment.Trim(),
        // "long, émouvant" → ["long", "émouvant"]
        Tags = (form.Tags ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct()
            .ToList()
    });
}
