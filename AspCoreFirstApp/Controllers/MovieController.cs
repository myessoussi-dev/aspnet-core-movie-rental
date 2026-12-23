using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.Controllers;

// Attribute routing (TP1 question 4): every URL is declared on the controller itself.
// The controller only talks to services: no DbContext, no repository (TP4).
// Closed by default: every action needs a connected user, the public ones are opened with [AllowAnonymous]
// and the catalog management is limited to administrators. (Two [Authorize] add up: both must pass.)
[Authorize]
[Route("Movie")]
public class MovieController(
    IMovieService movies,
    IGenreService genres,
    ICustomerService customers,
    IRentalService rentals,
    IReviewService reviews,
    ILogger<MovieController> logger) : Controller
{
    // GET /Movie  and  GET /Movie/Index?sortOrder=name_desc&page=2&pageSize=5
    [AllowAnonymous]
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        var result = await movies.GetPageAsync(sortOrder, page, pageSize);
        return View(new MovieIndexViewModel
        {
            Movies = result.Items,
            SortOrder = sortOrder,
            Page = result.Page,
            PageSize = result.PageSize,
            TotalPages = result.TotalPages
        });
    }

    // GET /Movie/Search?keyword=inter&genreId=...&onlyAvailable=true : every filter is optional
    [AllowAnonymous]
    [HttpGet("Search")]
    public async Task<IActionResult> Search(string? keyword, Guid? genreId, bool onlyAvailable = false)
        => View(new MovieSearchViewModel
        {
            Keyword = keyword,
            GenreId = genreId,
            OnlyAvailable = onlyAvailable,
            Genres = new SelectList(await genres.GetAllAsync(), nameof(Genre.Id), nameof(Genre.Name), genreId),
            Results = await movies.SearchAsync(keyword, genreId, onlyAvailable)
        });

    // GET /Movie/Details/1
    [AllowAnonymous]
    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var movie = await movies.GetWithGenreAsync(id);
        return movie is null ? NotFound() : View(await BuildDetailsAsync(movie, new ReviewFormModel()));
    }

    // POST /Movie/AddReview/1
    // Prefix: the fields of the form are named "NewReview.Rating", "NewReview.Comment"...
    [HttpPost("AddReview/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview([FromRoute] int id, [Bind(Prefix = "NewReview")] ReviewFormModel form)
    {
        // MongoDB would accept a review on an unknown movie: SQL Server is checked first.
        var movie = await movies.GetWithGenreAsync(id);
        if (movie is null)
            return NotFound();

        // Invalid: same page again, with the messages and the typed values.
        if (!ModelState.IsValid)
            return View(nameof(Details), await BuildDetailsAsync(movie, form));

        try
        {
            await reviews.AddAsync(id, form);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Review of movie {MovieId} could not be saved", id);
            ModelState.AddModelError("", "L'avis n'a pas pu être enregistré. Réessayez plus tard.");
            return View(nameof(Details), await BuildDetailsAsync(movie, form));
        }

        TempData["Success"] = "Merci pour votre avis.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /Movie/Rent/1
    [HttpPost("Rent/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent([FromRoute] int id, int customerId)
    {
        var result = await rentals.RentAsync(id, customerId);

        // TempData survives one redirect (Spring: RedirectAttributes.addFlashAttribute).
        if (result.Success)
            TempData["Success"] = "Film loué.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Details), new { id });
    }

    // GET /Movie/Create : empty form
    [Authorize(Roles = Roles.Admin)]
    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View();
    }

    // POST /Movie/Create
    [Authorize(Roles = Roles.Admin)]
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)   // Id and IsAvailable are never bound
    {
        await ValidateGenreAsync(movie.GenreId);
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        await movies.CreateAsync(movie.Name, movie.GenreId);
        return RedirectToAction(nameof(Index));
    }

    // GET /Movie/Edit/1 : form pre-filled with the current values
    [Authorize(Roles = Roles.Admin)]
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await movies.GetWithGenreAsync(id);
        if (movie is null)
            return NotFound();

        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    // POST /Movie/Edit/1
    [Authorize(Roles = Roles.Admin)]
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    // [FromRoute]: id comes ONLY from the URL. Without it, a form field "Id" would win over the route
    // (form values are read before route values) and the POST could edit another movie.
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Name,GenreId")] Movie input)
    {
        await ValidateGenreAsync(input.GenreId);
        if (ModelState.IsValid)
        {
            var result = await movies.UpdateAsync(id, input.Name, input.GenreId);
            if (result.Success)
                return RedirectToAction(nameof(Index));
            ModelState.AddModelError("", result.Error!);
        }

        input.Id = id;
        await LoadGenresAsync(input.GenreId);
        return View(input);
    }

    // GET /Movie/Delete/1 : confirmation page
    [Authorize(Roles = Roles.Admin)]
    [HttpGet("Delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await movies.GetWithGenreAsync(id);
        return movie is null ? NotFound() : View(movie);
    }

    // POST /Movie/Delete/1 : actual deletion
    // Named DeleteConfirmed because C# forbids two methods with the same signature Delete(int);
    // ActionName keeps "Delete" as the action name for routing and the form tag helper.
    [Authorize(Roles = Roles.Admin)]
    [HttpPost("Delete/{id:int}")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)   // same reason as Edit
    {
        var result = await movies.DeleteAsync(id);
        // Conflict: show the confirmation page again with the current values.
        return result.Success ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(Delete), new { id });
    }

    // GET /Movie/released/2020/03  and  /Movie/released/2020  (TP1 questions 1-3)
    [AllowAnonymous]
    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public IActionResult ByRelease(int year, int? month)
    {
        return month is null
            ? Content($"Movies released in {year} (whole year)")
            : Content($"Movies released in {year}/{month:D2}");
    }

    // Gathers the data of the movie page, for Details and for AddReview when the form is invalid.
    private async Task<MovieDetailsViewModel> BuildDetailsAsync(Movie movie, ReviewFormModel form)
    {
        var viewModel = new MovieDetailsViewModel { Movie = movie, NewReview = form };

        // Customers of the "Louer" form, only displayed when the movie is available.
        if (movie.IsAvailable)
            viewModel.Customers = (await customers.GetAllAsync())
                .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
                .ToList();

        // The reviews are secondary: if MongoDB fails, the movie is still displayed.
        try
        {
            viewModel.Reviews = await reviews.GetByMovieAsync(movie.Id);
            viewModel.AverageRating = await reviews.GetAverageRatingAsync(movie.Id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Reviews of movie {MovieId} could not be read", movie.Id);
            viewModel.ReviewsAvailable = false;
        }

        return viewModel;
    }

    // Fills the genre dropdown (asp-items="ViewBag.GenreId" in the views).
    private async Task LoadGenresAsync(Guid? selectedId = null)
        => ViewBag.GenreId = new SelectList(
            await genres.GetAllAsync(), nameof(Genre.Id), nameof(Genre.Name), selectedId);

    // A forged POST could send a GenreId that does not exist: without this check,
    // SaveChanges would fail on the foreign key with a 500 error.
    private async Task ValidateGenreAsync(Guid genreId)
    {
        if (!await genres.ExistsAsync(genreId))
            ModelState.AddModelError(nameof(Movie.GenreId), "Genre inconnu.");
    }
}
