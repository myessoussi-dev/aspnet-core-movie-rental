using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers;

// The customer always comes from the authentication cookie, never from the form or the URL:
// a user can only rent and read for themselves.
[Authorize]
public class RentalController(
    IRentalService rentals,
    ICustomerAccountService customerAccounts,
    UserManager<ApplicationUser> userManager) : Controller
{
    // POST /Rental/Louer/1
    [HttpPost("Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer([FromRoute] int movieId)
    {
        // Creates the customer if the registration could not do it (question Q8).
        var customerId = await customerAccounts.EnsureCustomerAsync(userManager.GetUserId(User)!);
        var result = customerId is null
            ? ServiceResult.Fail("Votre compte client n'a pas pu être créé. Réessayez.")
            : await rentals.RentAsync(movieId, customerId.Value);

        // TempData survives one redirect (Spring: RedirectAttributes.addFlashAttribute).
        if (result.Success)
            TempData["Success"] = "Film loué.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(MesLocations));
    }

    // After an expired session, the login page sends the browser back here with a GET.
    // Without this action, the user would get a 405 error page after logging in.
    [HttpGet("Rental/Louer/{movieId:int}")]
    public IActionResult LouerAfterLogin(int movieId)
        => RedirectToAction("Details", "Movie", new { id = movieId });

    // GET /Rental/MesLocations : only the rentals of the current user
    public async Task<IActionResult> MesLocations()
    {
        var customerId = await GetCustomerIdAsync();
        return View(customerId is null
            ? new List<RentalHistoryItemVm>()
            : await rentals.GetRentalHistoryAsync(customerId.Value));
    }

    // GET /Rental/Details/1 : 404 for the rental of someone else, as if it did not exist.
    // A 403 would confirm that the number exists.
    public async Task<IActionResult> Details(int id)
    {
        var customerId = await GetCustomerIdAsync();
        var rental = customerId is null ? null : await rentals.GetRentalAsync(id, customerId.Value);
        return rental is null ? NotFound() : View(rental);
    }

    // Read only: a GET must not create a customer.
    private async Task<int?> GetCustomerIdAsync() => (await userManager.GetUserAsync(User))?.CustomerId;
}
