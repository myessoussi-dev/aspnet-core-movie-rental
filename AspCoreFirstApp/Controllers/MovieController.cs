using AspCoreFirstApp.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Controllers;

// Attribute routing (question 4): every URL is declared on the controller itself.
// Prefix shared by all actions of this controller.
[Route("Movie")]
public class MovieController : Controller
{
    private readonly ApplicationDbContext _db;

    // The DI container injects the DbContext registered with AddDbContext in Program.cs.
    public MovieController(ApplicationDbContext db) => _db = db;

    // GET /Movie  and  GET /Movie/Index
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
    {
        var movies = await _db.Movies
            .AsNoTracking()          // read-only: EF does not track changes on these entities
            .OrderBy(m => m.Id)
            .ToListAsync();          // the SQL query is sent here

        return View(movies);
    }

    // GET /Movie/Details/1
    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var movie = await _db.Movies
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (movie is null)
            return NotFound();

        return View(movie);
    }

    // GET /Movie/Edit/1
    [HttpGet("Edit/{id:int}")]
    public IActionResult Edit(int id)
    {
        return Content("Test Id" + id);
    }

    // GET /Movie/released/2020/03  and  /Movie/released/2020  (questions 1-3)
    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public IActionResult ByRelease(int year, int? month)
    {
        return month is null
            ? Content($"Movies released in {year} (whole year)")
            : Content($"Movies released in {year}/{month:D2}");
    }
}
