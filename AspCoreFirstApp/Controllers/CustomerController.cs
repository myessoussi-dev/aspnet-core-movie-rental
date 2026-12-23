using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AspCoreFirstApp.Controllers;

// Conventional routing (no attribute): URLs come from the "default" route in Program.cs.
// Names and emails of the customers: administrators only.
[Authorize(Roles = Roles.Admin)]
public class CustomerController(ICustomerService customers, IMovieService movies) : Controller
{
    // GET /Customer
    public async Task<IActionResult> Index() => View(await customers.GetListAsync());

    // GET /Customer/CompareSql : SQL of Include vs Select (TP3 question 2)
    public IActionResult CompareSql() => Content($"""
        -- Include
        {customers.GetIncludeSql()}

        -- Select
        {customers.GetSelectSql()}
        """);

    // GET /Customer/Create
    public async Task<IActionResult> Create()
    {
        await LoadMembershipsAsync();
        return View();
    }

    // POST /Customer/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer customer)
    {
        // A forged POST could send an unknown type: show a message instead of a foreign key error.
        if (!await customers.MembershipTypeExistsAsync(customer.MembershipTypeId))
            ModelState.AddModelError(nameof(Customer.MembershipTypeId), "Type d'abonnement inconnu.");

        if (!ModelState.IsValid)
        {
            // ModelState = dictionary field -> errors. SelectMany flattens it (Java: flatMap).
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            await LoadMembershipsAsync();   // ViewBag only lives for one request: reload the dropdown
            return View(customer);
        }

        await customers.CreateAsync(customer.Name, customer.Email, customer.MembershipTypeId);
        return RedirectToAction(nameof(Index));
    }

    // GET /Customer/ByMovie/1 : one movie + the customers who rented it
    public async Task<IActionResult> ByMovie(int id)
    {
        var movie = await movies.GetWithGenreAsync(id);
        if (movie is null)
            return NotFound();

        return View(new MovieCustomerViewModel
        {
            Movie = movie,
            Customers = await customers.GetByMovieAsync(id)
        });
    }

    // GET /Customer/CustomerDetails/1
    public async Task<IActionResult> CustomerDetails(int id)
        => Content((await customers.GetByIdAsync(id))?.Name ?? "Client introuvable");

    private async Task LoadMembershipsAsync()
        => ViewBag.Memberships = (await customers.GetMembershipTypesAsync())
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
}
