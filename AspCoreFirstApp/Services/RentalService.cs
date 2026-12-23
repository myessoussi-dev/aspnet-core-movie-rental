using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

// Works on TWO databases, so there is no common transaction (see docs/adr/0001) and no SQL join.
public class RentalService(
    IMovieRepository movies,
    IGenericRepository<Rental> rentals,
    IGenericRepository<Customer> customers,
    ICatalogUnitOfWork catalogUnitOfWork,
    IRentalUnitOfWork rentalUnitOfWork,
    ILogger<RentalService> logger) : IRentalService
{
    public async Task<ServiceResult> RentAsync(int movieId, int customerId)
    {
        if (!await customers.Query().AnyAsync(c => c.Id == customerId))
            return ServiceResult.Fail("Client introuvable.");

        // No foreign key between the databases: this check replaces it.
        var movie = await movies.GetByIdAsync(movieId);
        if (movie is null)
            return ServiceResult.Fail("Film introuvable.");
        if (!movie.IsAvailable)
            return ServiceResult.Fail("Ce film est déjà loué.");

        // Write 1 (CinemaDb): reserve the movie. It comes first on purpose: if the application stops
        // between the two writes, the movie is wrongly blocked but can never be rented twice.
        movie.IsAvailable = false;
        try
        {
            // UPDATE ... WHERE Id = @id AND Version = @version : 0 row updated = someone was faster.
            await catalogUnitOfWork.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("Ce film vient d'être loué ou modifié par quelqu'un d'autre.");
        }

        // Write 2 (RentalDb): record the rental.
        try
        {
            await rentals.AddAsync(new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow });
            await rentalUnitOfWork.SaveChangesAsync();
        }
        catch (Exception ex)   // any failure (constraint, network...) must release the movie
        {
            logger.LogError(ex, "Rental of movie {MovieId} failed, releasing the movie", movieId);
            await ReleaseMovieAsync(movieId);
            return ServiceResult.Fail("La location n'a pas pu être enregistrée. Réessayez.");
        }

        return ServiceResult.Ok;
    }

    // Compensation: write 1 is already committed, a rollback is impossible, so we do the opposite operation.
    private async Task ReleaseMovieAsync(int movieId)
    {
        try
        {
            // Direct UPDATE without the version check: an edit of the title in the meantime must not block it.
            await movies.Query()
                .Where(m => m.Id == movieId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, true));
        }
        catch (Exception ex)
        {
            // Known limit: the movie stays blocked and must be released by hand.
            logger.LogCritical(ex, "Movie {MovieId} could not be released", movieId);
        }
    }

    public Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
        => WithMovieNamesAsync(RentalsOf(customerId));

    // Ownership check in the WHERE: without it, changing the id in the URL shows the rental
    // of another customer (IDOR, question Q11).
    public async Task<RentalHistoryItemVm?> GetRentalAsync(int rentalId, int customerId)
        => (await WithMovieNamesAsync(RentalsOf(customerId).Where(r => r.Id == rentalId))).FirstOrDefault();

    // 9. The n last rentals of a customer
    public Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n)
        => WithMovieNamesAsync(RentalsOf(customerId).Take(n));

    // 10. Most rented movies. Query 1 (RentalDb) counts, query 2 (CinemaDb) reads the titles.
    public async Task<List<MovieRentalCountVm>> GetMostRentedMoviesAsync(int top)
    {
        var counts = await rentals.Query()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ThenBy(x => x.MovieId)
            .Take(top)
            .ToListAsync();

        var names = await GetMovieNamesAsync(counts.Select(x => x.MovieId));
        return counts.Select(x => new MovieRentalCountVm(NameOf(names, x.MovieId), x.Count)).ToList();
    }

    // 11. Movies never rented: the rented ids come from RentalDb, then NOT IN on CinemaDb.
    public async Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync()
    {
        var rentedIds = await rentals.Query().Select(r => r.MovieId).Distinct().ToListAsync();
        return await movies.Query()
            .Where(m => !rentedIds.Contains(m.Id))
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm(m.Name, m.Genre!.Name, m.IsAvailable))
            .ToListAsync();
    }

    // 12. Average number of rentals per customer. Customers without rentals count as 0.
    // double? : AVG returns NULL when there is no customer.
    public async Task<double> GetAverageRentalsPerCustomerAsync()
        => await customers.Query()
            .Select(c => (double?)c.Rentals.Count())
            .AverageAsync() ?? 0;

    private IQueryable<Rental> RentalsOf(int customerId)
        => rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt).ThenByDescending(r => r.Id);

    // Always 2 queries, whatever the number of rentals. Reading each title inside a loop
    // would send 1 + N queries (the "N+1" problem).
    private async Task<List<RentalHistoryItemVm>> WithMovieNamesAsync(IQueryable<Rental> query)
    {
        var list = await query.ToListAsync();                              // query 1: RentalDb
        var names = await GetMovieNamesAsync(list.Select(r => r.MovieId)); // query 2: CinemaDb
        return list.Select(r => new RentalHistoryItemVm(r.Id, NameOf(names, r.MovieId), r.RentedAt)).ToList();
    }

    private async Task<Dictionary<int, string>> GetMovieNamesAsync(IEnumerable<int> movieIds)
    {
        var ids = movieIds.Distinct().ToList();
        return await movies.Query()
            .Where(m => ids.Contains(m.Id))   // WHERE Id IN (...)
            .Select(m => new { m.Id, m.Name })
            .ToDictionaryAsync(m => m.Id, m => m.Name);
    }

    // No foreign key: the movie of an old rental may have been deleted.
    private static string NameOf(Dictionary<int, string> names, int movieId)
        => names.GetValueOrDefault(movieId, "(film supprimé)");
}
