using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers;

public class ReviewController : Controller
{
    private readonly IReviewService _reviews;

    public ReviewController(IReviewService reviews) => _reviews = reviews;

    // GET /Review/ByMovie/1 : the reviews of a movie as JSON (no view)
    public async Task<IActionResult> ByMovie(int id)
        => Json(await _reviews.GetByMovieAsync(id));
}
