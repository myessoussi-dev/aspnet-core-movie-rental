using AspCoreFirstApp.Models;
using AspCoreFirstApp.Services;
using AspCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AspCoreFirstApp.Controllers;

// Shows the result of the 12 LINQ queries of TP4 on one page. The queries are in the services.
// Contains the rentals of the customers: administrators only.
[Authorize(Roles = Roles.Admin)]
public class LinqController(
    IMovieService movies,
    IGenreService genres,
    IRentalService rentals,
    ICustomerService customers) : Controller
{
    // GET /Linq?genreId=...&customerId=1&keyword=in
    public async Task<IActionResult> Index(Guid? genreId, int? customerId, string? keyword = "in", int page = 1, int pageSize = 5)
    {
        var allGenres = await genres.GetAllAsync();
        var allCustomers = await customers.GetAllAsync();
        var genre = allGenres.FirstOrDefault(g => g.Id == genreId) ?? allGenres.FirstOrDefault();
        var customer = allCustomers.FirstOrDefault(c => c.Id == customerId) ?? allCustomers.FirstOrDefault();
        if (genre is null || customer is null)
            return Content("Aucun genre ou aucun client dans la base.");

        return View(new LinqDemoViewModel
        {
            GenreName = genre.Name,
            CustomerName = customer.Name,
            ByGenreName = await movies.GetByGenreNameAsync(genre.Name),
            AllOrdered = await movies.GetAllOrderedAsync(),
            ByGenreId = await movies.GetByGenreIdAsync(genre.Id),
            AvailableByGenre = await movies.GetAvailableByGenreAsync(genre.Id, "name", page, pageSize),
            MovieList = await movies.GetMovieListAsync(),
            CountByGenre = await movies.GetMovieCountByGenreAsync(),
            Search = await movies.SearchAsync(keyword, null, onlyAvailable: true),
            CanDeleteGenre = await genres.CanDeleteGenreAsync(genre.Id),
            LastRentals = await rentals.GetLastRentalsAsync(customer.Id, 3),
            MostRented = await rentals.GetMostRentedMoviesAsync(3),
            NeverRented = await rentals.GetNeverRentedMoviesAsync(),
            AverageRentals = await rentals.GetAverageRentalsPerCustomerAsync()
        });
    }

    // GET /Linq/Sql?genreId=... : SQL of query 4, then the version with ToList() too early
    public IActionResult Sql(Guid genreId, int page = 2, int pageSize = 2)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);
        return Content($"""
            -- Skip/Take before ToList: SQL Server sorts and paginates
            {movies.GetPaginationSql(genreId, page, pageSize)}

            -- ToList() too early: every available movie of the genre is loaded, then sorted and cut in memory
            {movies.GetEarlyToListSql(genreId)}

            -- Same result on both sides
            Early ToList: {string.Join(", ", movies.GetAvailableByGenreEarlyToList(genreId, page, pageSize).Select(m => m.Name))}
            """);
    }
}
