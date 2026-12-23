using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllAsync();
    Task<Genre?> GetByIdAsync(Guid id);
    Task<bool> ExistsAsync(Guid id);
    Task CreateAsync(string name);
    Task<bool> UpdateAsync(Guid id, string name);
    Task<bool> CanDeleteGenreAsync(Guid genreId);
    Task<ServiceResult> DeleteAsync(Guid id);
}

public class GenreService(
    IGenericRepository<Genre> genres,
    IMovieRepository movies,
    ICatalogUnitOfWork unitOfWork) : IGenreService
{
    private const string StillUsed = "Ce genre contient encore des films : il ne peut pas être supprimé.";

    public Task<List<Genre>> GetAllAsync() => genres.Query().OrderBy(g => g.Name).ToListAsync();

    public Task<Genre?> GetByIdAsync(Guid id) => genres.Query().FirstOrDefaultAsync(g => g.Id == id);

    public Task<bool> ExistsAsync(Guid id) => genres.Query().AnyAsync(g => g.Id == id);

    public async Task CreateAsync(string name)
    {
        await genres.AddAsync(new Genre { Name = name });
        await unitOfWork.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(Guid id, string name)
    {
        var genre = await genres.GetByIdAsync(id);
        if (genre is null)
            return false;

        genre.Name = name;
        await unitOfWork.SaveChangesAsync();
        return true;
    }

    // 8. True only if the genre has no movie. Same result with All: AllAsync(m => m.GenreId != genreId).
    // Any stops at the first movie found (SQL: EXISTS), no need to count them.
    public async Task<bool> CanDeleteGenreAsync(Guid genreId)
        => !await movies.Query().AnyAsync(m => m.GenreId == genreId);

    public async Task<ServiceResult> DeleteAsync(Guid id)
    {
        var genre = await genres.GetByIdAsync(id);
        if (genre is null)
            return ServiceResult.Ok;   // already deleted
        if (!await CanDeleteGenreAsync(id))
            return ServiceResult.Fail(StillUsed);

        genres.Remove(genre);
        try
        {
            await unitOfWork.SaveChangesAsync();
            return ServiceResult.Ok;
        }
        catch (DbUpdateException)
        {
            // A movie was added between the check and the DELETE: the Restrict foreign key refused it.
            return ServiceResult.Fail(StillUsed);
        }
    }
}
