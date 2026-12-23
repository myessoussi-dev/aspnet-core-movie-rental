using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Controllers;

// Conventional routing (no attribute): URLs come from the "default" route in Program.cs.
public class CustomerController : Controller
{
    private readonly RentalDbContext _db;             // customers, membership types, rentals
    private readonly ApplicationDbContext _catalog;   // movies (other database)

    public CustomerController(RentalDbContext db, ApplicationDbContext catalog)
    {
        _db = db;
        _catalog = catalog;
    }

    // GET /Customer
    public async Task<IActionResult> Index()
        => View(await CustomersWithSelect().ToListAsync());

    // Solution 1: Include loads the full entities (every column of both tables).
    private IQueryable<Customer> CustomersWithInclude()
        => _db.Customers
            .AsNoTracking()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

    // Solution 2: Select reads only the useful columns. No Include needed: using
    // c.MembershipType inside Select is enough for EF to generate the JOIN.
    private IQueryable<CustomerListItemViewModel> CustomersWithSelect()
        => _db.Customers
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListItemViewModel
            {
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType!.Name,
                DiscountPercent = c.MembershipType.DiscountPercent
            });

    // GET /Customer/CompareSql : SQL of both solutions + effect of AsNoTracking (TP3 question 2)
    public async Task<IActionResult> CompareSql()
    {
        await CustomersWithInclude().ToListAsync();
        var trackedWithout = _db.ChangeTracker.Entries().Count();

        await CustomersWithInclude().AsTracking().ToListAsync();
        var trackedWith = _db.ChangeTracker.Entries().Count();

        return Content($"""
            -- Include
            {CustomersWithInclude().ToQueryString()}

            -- Select
            {CustomersWithSelect().ToQueryString()}

            -- Entities tracked by the DbContext after the Include query
            AsNoTracking: {trackedWithout}
            Tracking:     {trackedWith}
            """);
    }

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
        if (!await _db.MembershipTypes.AnyAsync(m => m.Id == customer.MembershipTypeId))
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

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET /Customer/ByMovie/1 : one movie + the customers who rented it
    public async Task<IActionResult> ByMovie(int id)
    {
        // Two databases = two queries: no JOIN possible between Movies and Rentals.
        var movie = await _catalog.Movies.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null)
            return NotFound();

        var viewModel = new MovieCustomerViewModel
        {
            Movie = movie,
            Customers = await _db.Customers
                .AsNoTracking()
                .Where(c => c.Rentals.Any(r => r.MovieId == id))   // EXISTS: no duplicate customers
                .OrderBy(c => c.Name)
                .ToListAsync(),
        };

        return View(viewModel);
    }

    // GET /Customer/CustomerDetails/1
    public async Task<IActionResult> CustomerDetails(int id)
    {
        var customer = await _db.Customers.FindAsync(id);
        return Content(customer is null ? "Client introuvable" : customer.Name);
    }

    private async Task LoadMembershipsAsync()
        => ViewBag.Memberships = await _db.MembershipTypes
            .AsNoTracking()
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToListAsync();
}
