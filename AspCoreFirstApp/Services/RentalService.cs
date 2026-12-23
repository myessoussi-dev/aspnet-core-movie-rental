using AspCoreFirstApp.Data;
using AspCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

// record = immutable class, like in Java. Error is the message shown to the user.
public record RentalResult(bool Success, string? Error = null);

// Renting a movie writes to TWO databases, so there is no common transaction:
// each SaveChanges commits on its own.
public class RentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rentals;
    private readonly ILogger<RentalService> _logger;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rentals, ILogger<RentalService> logger)
    {
        _catalog = catalog;
        _rentals = rentals;
        _logger = logger;
    }

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        if (!await _rentals.Customers.AnyAsync(c => c.Id == customerId))
            return new RentalResult(false, "Client introuvable.");

        // No foreign key between the databases: this check replaces it.
        var movie = await _catalog.Movies.FindAsync(movieId);
        if (movie is null)
            return new RentalResult(false, "Film introuvable.");
        if (!movie.IsAvailable)
            return new RentalResult(false, "Ce film est déjà loué.");

        // Write 1 (CinemaDb): reserve the movie. It comes first on purpose: if the application stops
        // between the two writes, the movie is wrongly blocked but can never be rented twice.
        movie.IsAvailable = false;
        try
        {
            // UPDATE ... WHERE Id = @id AND Version = @version : 0 row updated = someone was faster.
            await _catalog.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new RentalResult(false, "Ce film vient d'être loué ou modifié par quelqu'un d'autre.");
        }

        // Write 2 (RentalDb): record the rental.
        _rentals.Rentals.Add(new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow });
        try
        {
            await _rentals.SaveChangesAsync();
        }
        catch (Exception ex)   // any failure (constraint, network...) must release the movie
        {
            _logger.LogError(ex, "Rental of movie {MovieId} failed, releasing the movie", movieId);
            await ReleaseMovieAsync(movieId);
            return new RentalResult(false, "La location n'a pas pu être enregistrée. Réessayez.");
        }

        return new RentalResult(true);
    }

    // Compensation: write 1 is already committed, a rollback is impossible, so we do the opposite operation.
    private async Task ReleaseMovieAsync(int movieId)
    {
        try
        {
            // Direct UPDATE without the version check: an edit of the title in the meantime must not block it.
            await _catalog.Movies
                .Where(m => m.Id == movieId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, true));
        }
        catch (Exception ex)
        {
            // Known limit: the movie stays blocked and must be released by hand.
            _logger.LogCritical(ex, "Movie {MovieId} could not be released", movieId);
        }
    }
}
