using AspCoreFirstApp.Models;

namespace AspCoreFirstApp.ViewModels;

// Movie page: gathers data from SQL Server and MongoDB.
public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();                    // SQL Server, CinemaDb
    public List<Review> Reviews { get; set; } = new();           // MongoDB
    public double? AverageRating { get; set; }                   // MongoDB, null without reviews

    // false when MongoDB does not answer: the page is displayed without the reviews.
    public bool ReviewsAvailable { get; set; } = true;

    public ReviewFormModel NewReview { get; set; } = new();
}
