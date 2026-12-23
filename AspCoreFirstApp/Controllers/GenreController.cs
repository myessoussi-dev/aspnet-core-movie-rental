using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers;

[Authorize(Roles = Roles.Admin)]
public class GenreController(IGenreService genres) : Controller
{
    // GET /Genre : the list is public
    [AllowAnonymous]
    public async Task<IActionResult> Index() => View(await genres.GetAllAsync());

    // GET /Genre/Create : shows the empty form
    public IActionResult Create() => View();

    // POST /Genre/Create : receives the submitted form
    [HttpPost]
    [ValidateAntiForgeryToken]                    // rejects the POST if the anti-CSRF token is missing or invalid
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)   // only Name is bound (no over-posting of Id)
    {
        if (!ModelState.IsValid)
            return View(genre);                   // redisplay the form with the errors

        await genres.CreateAsync(genre.Name);
        return RedirectToAction(nameof(Index));   // Post/Redirect/Get pattern
    }

    // GET /Genre/Edit/{guid}
    public async Task<IActionResult> Edit(Guid id)
    {
        var genre = await genres.GetByIdAsync(id);
        return genre is null ? NotFound() : View(genre);
    }

    // POST /Genre/Edit/{guid}
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] Guid id, [Bind("Name")] Genre input)
    {
        if (!ModelState.IsValid)
        {
            input.Id = id;
            return View(input);
        }

        return await genres.UpdateAsync(id, input.Name) ? RedirectToAction(nameof(Index)) : NotFound();
    }

    // GET /Genre/Delete/{guid} : confirmation page
    public async Task<IActionResult> Delete(Guid id)
    {
        var genre = await genres.GetByIdAsync(id);
        if (genre is null)
            return NotFound();

        ViewBag.CanDelete = await genres.CanDeleteGenreAsync(id);
        return View(genre);
    }

    // POST /Genre/Delete/{guid}
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] Guid id)
    {
        var result = await genres.DeleteAsync(id);
        if (!result.Success)
            TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Index));
    }
}
