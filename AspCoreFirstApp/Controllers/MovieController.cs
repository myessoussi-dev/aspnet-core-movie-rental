using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Controllers;

// Attribute routing (TP1 question 4): every URL is declared on the controller itself.
// Prefix shared by all actions of this controller.
[Route("Movie")]
public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly RentalDbContext _rentalDb;
    private readonly RentalService _rentalService;
    private readonly ReviewService _reviews;
    private readonly ILogger<MovieController> _logger;

    // The DI container injects the services registered in Program.cs.
    public MovieController(ApplicationDbContext db, RentalDbContext rentalDb, RentalService rentalService,
        ReviewService reviews, ILogger<MovieController> logger)
    {
        _db = db;
        _rentalDb = rentalDb;
        _rentalService = rentalService;
        _reviews = reviews;
        _logger = logger;
    }

    private const int MaxPageSize = 50;

    // GET /Movie  and  GET /Movie/Index?sortOrder=name_desc&page=2&pageSize=5
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
    {
        // Values come from the URL: never trust them (pageSize=1000000 would load the whole table).
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var totalCount = await _db.Movies.CountAsync();   // 1st SQL query: SELECT COUNT(*)
        // Math.Max: an empty table still has one (empty) page.
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        // IQueryable = a query being built: nothing is sent to the database yet.
        IQueryable<Movie> query = _db.Movies
            .AsNoTracking()          // read-only: EF does not track changes on these entities
            .Include(m => m.Genre);  // JOIN Genres: fills movie.Genre (null otherwise)

        // Whitelist of sorts. ThenBy(Id): stable order between movies with the same name or genre,
        // otherwise a movie could appear on two pages, or on none.
        query = sortOrder switch
        {
            "name"       => query.OrderBy(m => m.Name).ThenBy(m => m.Id),
            "name_desc"  => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
            "genre"      => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Id),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Id),
            _            => query.OrderBy(m => m.Id)   // default, and any unknown value
        };

        var movies = await query
            .Skip((page - 1) * pageSize)   // OFFSET
            .Take(pageSize)                // FETCH NEXT
            .ToListAsync();                // 2nd SQL query, sent here

        return View(new MovieIndexViewModel
        {
            Movies = movies,
            SortOrder = sortOrder,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages
        });
    }

    // GET /Movie/Details/1
    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (movie is null)
            return NotFound();

        return View(await BuildDetailsAsync(movie, new ReviewFormModel()));
    }

    // POST /Movie/AddReview/1
    // Prefix: the fields of the form are named "NewReview.Rating", "NewReview.Comment"...
    [HttpPost("AddReview/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview([FromRoute] int id, [Bind(Prefix = "NewReview")] ReviewFormModel form)
    {
        // MongoDB would accept a review on an unknown movie: SQL Server is checked first.
        var movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null)
            return NotFound();

        // Invalid: same page again, with the messages and the typed values.
        if (!ModelState.IsValid)
            return View(nameof(Details), await BuildDetailsAsync(movie, form));

        try
        {
            await _reviews.AddAsync(new Review
            {
                MovieId = id,
                Rating = form.Rating!.Value,   // not null: checked by [Required]
                Comment = string.IsNullOrWhiteSpace(form.Comment) ? null : form.Comment.Trim(),
                Tags = (form.Tags ?? "")
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Distinct()
                    .ToList()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Review of movie {MovieId} could not be saved", id);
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
        var result = await _rentalService.RentAsync(id, customerId);

        // TempData survives one redirect (Spring: RedirectAttributes.addFlashAttribute).
        if (result.Success)
            TempData["Success"] = "Film loué.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Details), new { id });
    }

    // GET /Movie/Create : empty form
    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View();
    }

    // POST /Movie/Create
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)   // Id is never bound
    {
        await ValidateGenreAsync(movie.GenreId);
        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET /Movie/Edit/1 : form pre-filled with the current values
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null)
            return NotFound();

        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    // POST /Movie/Edit/1
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    // [FromRoute]: id comes ONLY from the URL. Without it, a form field "Id" would win over the route
    // (form values are read before route values) and the POST could edit another movie.
    public async Task<IActionResult> Edit([FromRoute] int id, [Bind("Name,GenreId")] Movie input)
    {
        await ValidateGenreAsync(input.GenreId);
        if (!ModelState.IsValid)
        {
            input.Id = id;
            await LoadGenresAsync(input.GenreId);
            return View(input);
        }

        // New request = new DbContext: reload the movie so that it is tracked.
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null)
            return NotFound();       // deleted in the meantime

        // Copy only the fields of the form: the other columns keep their database values.
        movie.Name = input.Name;
        movie.GenreId = input.GenreId;

        try
        {
            await _db.SaveChangesAsync(); // change tracker → UPDATE of the changed columns only
        }
        catch (DbUpdateConcurrencyException)
        {
            // Rented, edited or deleted between FindAsync and SaveChanges (see Movie.Version).
            ModelState.AddModelError("", "Ce film vient d'être modifié par quelqu'un d'autre. Réessayez.");
            input.Id = id;
            await LoadGenresAsync(input.GenreId);
            return View(input);
        }
        return RedirectToAction(nameof(Index));
    }

    // GET /Movie/Delete/1 : confirmation page
    [HttpGet("Delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (movie is null)
            return NotFound();

        return View(movie);
    }

    // POST /Movie/Delete/1 : actual deletion
    // Named DeleteConfirmed because C# forbids two methods with the same signature Delete(int);
    // ActionName keeps "Delete" as the action name for routing and the form tag helper.
    [HttpPost("Delete/{id:int}")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id)   // same reason as Edit
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is not null)
        {
            _db.Movies.Remove(movie);
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Changed in the meantime: show the confirmation page again with the current values.
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        return RedirectToAction(nameof(Index));
    }

    // GET /Movie/released/2020/03  and  /Movie/released/2020  (TP1 questions 1-3)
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
            viewModel.Customers = await _rentalDb.Customers
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
                .ToListAsync();

        // The reviews are secondary: if MongoDB fails, the movie is still displayed.
        try
        {
            viewModel.Reviews = await _reviews.GetByMovieAsync(movie.Id);
            viewModel.AverageRating = await _reviews.GetAverageRatingAsync(movie.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Reviews of movie {MovieId} could not be read", movie.Id);
            viewModel.ReviewsAvailable = false;
        }

        return viewModel;
    }

    // Fills the genre dropdown (asp-items="ViewBag.GenreId" in the views).
    private async Task LoadGenresAsync(Guid? selectedId = null)
    {
        var genres = await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
        ViewBag.GenreId = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), selectedId);
    }

    // A forged POST could send a GenreId that does not exist: without this check,
    // SaveChanges would fail on the foreign key with a 500 error.
    private async Task ValidateGenreAsync(Guid genreId)
    {
        if (!await _db.Genres.AnyAsync(g => g.Id == genreId))
            ModelState.AddModelError(nameof(Movie.GenreId), "Genre inconnu.");
    }
}
