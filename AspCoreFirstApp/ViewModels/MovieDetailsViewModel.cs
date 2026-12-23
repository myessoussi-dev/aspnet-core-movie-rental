using AspCoreFirstApp.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.ViewModels;

// Movie page: gathers data from the three databases.
public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();                    // SQL Server, CinemaDb
    public List<SelectListItem> Customers { get; set; } = new(); // SQL Server, RentalDb
    public List<Review> Reviews { get; set; } = new();           // MongoDB
    public double? AverageRating { get; set; }                   // MongoDB, null without reviews

    // false when MongoDB does not answer: the page is displayed without the reviews.
    public bool ReviewsAvailable { get; set; } = true;

    public ReviewFormModel NewReview { get; set; } = new();
}
