using AspCoreFirstApp.Data;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers;

// Conventional routing (no attribute): URLs come from the "default" route in Program.cs.
public class CustomerController : Controller
{
    // GET /Customer/ByMovie/1  (question 5): one movie + the customers who booked it
    public IActionResult ByMovie(int id)
    {
        var movie = InMemoryData.Movies.FirstOrDefault(m => m.Id == id);
        if (movie is null)
            return NotFound();

        var customerIds = InMemoryData.Reservations
            .Where(r => r.MovieId == id)
            .Select(r => r.CustomerId);

        var viewModel = new MovieCustomerViewModel
        {
            Movie = movie,
            Customers = InMemoryData.Customers
                .Where(c => customerIds.Contains(c.Id))
                .ToList(),
        };

        return View(viewModel);
    }

    // GET /Customer/CustomerDetails/1  (question 6)
    public IActionResult CustomerDetails(int id)
    {
        var customer = InMemoryData.Customers.FirstOrDefault(c => c.Id == id);
        return Content(customer is null ? "Client introuvable" : customer.Name ?? "");
    }
}
