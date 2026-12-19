using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Controllers;

public class GenreController : Controller
{
    private readonly ApplicationDbContext _db;

    public GenreController(ApplicationDbContext db) => _db = db;

    // GET /Genre
    public async Task<IActionResult> Index()
        => View(await _db.Genres.AsNoTracking().ToListAsync());

    // GET /Genre/Create : shows the empty form
    public IActionResult Create() => View();

    // POST /Genre/Create : receives the submitted form
    [HttpPost]
    [ValidateAntiForgeryToken]                    // rejects the POST if the anti-CSRF token is missing or invalid
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)   // only Name is bound (no over-posting of Id)
    {
        if (!ModelState.IsValid)
            return View(genre);                   // redisplay the form with the errors

        _db.Genres.Add(genre);                    // tracked as "Added" (no SQL yet)
        await _db.SaveChangesAsync();             // INSERT sent here
        return RedirectToAction(nameof(Index));   // Post/Redirect/Get pattern
    }
}
