using System.Linq.Expressions;
using AspCoreFirstApp.Models;
using AspCoreFirstApp.Repositories;
using AspCoreFirstApp.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AspCoreFirstApp.Services;

public class MovieService(
    IMovieRepository movies,
    IGenericRepository<Genre> genres,
    ICatalogUnitOfWork unitOfWork) : IMovieService
{
    private const int MaxPageSize = 50;

    // Shared projection. An Expression, so that EF can translate it: only 3 columns are read.
    private static readonly Expression<Func<Movie, MovieListItemVm>> ToListItem =
        m => new MovieListItemVm(m.Name, m.Genre!.Name, m.IsAvailable);

    // ---------- Catalog management ----------

    public Task<PagedResult<Movie>> GetPageAsync(string? sortOrder, int page, int pageSize)
        => ToPageAsync(Sort(movies.Query().Include(m => m.Genre), sortOrder), page, pageSize);

    public Task<Movie?> GetWithGenreAsync(int id)
        => movies.Query().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);

    public async Task CreateAsync(string name, Guid genreId)
    {
        await movies.AddAsync(new Movie { Name = name, GenreId = genreId, IsAvailable = true });
        await unitOfWork.SaveChangesAsync();
    }

    public async Task<ServiceResult> UpdateAsync(int id, string name, Guid genreId)
    {
        var movie = await movies.GetByIdAsync(id);   // tracked
        if (movie is null)
            return ServiceResult.Fail("Ce film n'existe plus.");

        // Copy only the fields of the form: IsAvailable keeps its database value.
        movie.Name = name;
        movie.GenreId = genreId;
        return await SaveAsync();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var movie = await movies.GetByIdAsync(id);
        if (movie is null)
            return ServiceResult.Ok;   // already deleted

        movies.Remove(movie);
        return await SaveAsync();
    }

    private async Task<ServiceResult> SaveAsync()
    {
        try
        {
            await unitOfWork.SaveChangesAsync();
            return ServiceResult.Ok;
        }
        catch (DbUpdateConcurrencyException)
        {
            // Rented, edited or deleted in the meantime (see Movie.Version).
            return ServiceResult.Fail("Ce film vient d'être modifié par quelqu'un d'autre. Réessayez.");
        }
    }

    // ---------- LINQ queries ----------

    // 1. Movies of the genre chosen by the user (by name)
    public Task<List<MovieListItemVm>> GetByGenreNameAsync(string genreName)
        => movies.Query().Where(m => m.Genre!.Name == genreName).OrderBy(m => m.Name).Select(ToListItem).ToListAsync();

    // 2. All movies by name, then by genre
    public Task<List<MovieListItemVm>> GetAllOrderedAsync()
        => movies.Query().OrderBy(m => m.Name).ThenBy(m => m.Genre!.Name).Select(ToListItem).ToListAsync();

    // 3. Movies by GenreId
    public async Task<List<MovieListItemVm>> GetByGenreIdAsync(Guid genreId)
        => (await movies.GetByGenreAsync(genreId))
            .Select(m => new MovieListItemVm(m.Name, m.Genre!.Name, m.IsAvailable))
            .ToList();

    // 4. Available movies of a genre, sorted and paginated
    public async Task<PagedResult<MovieListItemVm>> GetAvailableByGenreAsync(
        Guid genreId, string? sortOrder, int page, int pageSize)
        => await ToPageAsync(Sort(AvailableOfGenre(genreId), sortOrder).Select(ToListItem), page, pageSize);

    // 5. Projection: the Movie entity is not exposed
    public Task<List<MovieListItemVm>> GetMovieListAsync()
        => movies.Query().OrderBy(m => m.Id).Select(ToListItem).ToListAsync();

    // 6. Number of movies per genre, including genres without movies.
    // Starts from the genres: grouping the movies would lose the empty genres.
    // SelectMany + DefaultIfEmpty = LEFT JOIN, an empty genre gives one row with a null movie.
    public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync()
    {
        var counts = await genres.Query()
            .SelectMany(g => g.Movies.DefaultIfEmpty(), (g, m) => new { g.Id, g.Name, MovieId = (int?)m!.Id })
            .GroupBy(x => new { x.Id, x.Name })
            .Select(g => new { g.Key.Name, Count = g.Count(x => x.MovieId != null) })
            .OrderByDescending(x => x.Count).ThenBy(x => x.Name)
            .ToListAsync();
        return counts.Select(x => new GenreCountVm(x.Name, x.Count)).ToList();
    }

    // 7. Optional filters: each Where is added to the same IQueryable, a single SQL query is sent.
    public Task<List<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        var query = movies.Query();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            // LOWER on both sides: case-insensitive whatever the collation of the database.
            var lowered = keyword.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(lowered));
        }
        if (genreId is not null)
            query = query.Where(m => m.GenreId == genreId);
        if (onlyAvailable)
            query = query.Where(m => m.IsAvailable);

        return query.OrderBy(m => m.Name).ThenBy(m => m.Id).Select(ToListItem).ToListAsync();
    }

    // ---------- SQL of query 4 ----------

    public string GetPaginationSql(Guid genreId, int page, int pageSize)
        => Sort(AvailableOfGenre(genreId), "name").Select(ToListItem)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToQueryString();

    // What is sent to the database when ToList() comes first: no OFFSET/FETCH.
    public string GetEarlyToListSql(Guid genreId)
        => AvailableOfGenre(genreId).Include(m => m.Genre).ToQueryString();

    // WRONG ON PURPOSE (TP4 I.5): ToList() runs the query immediately and loads every movie of the genre.
    // The rest is LINQ to Objects: sort and pagination are done in the memory of the application.
    public List<MovieListItemVm> GetAvailableByGenreEarlyToList(Guid genreId, int page, int pageSize)
        => AvailableOfGenre(genreId).Include(m => m.Genre)
            .ToList()
            .OrderBy(m => m.Name).ThenBy(m => m.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(m => new MovieListItemVm(m.Name, m.Genre!.Name, m.IsAvailable))
            .ToList();

    // ---------- Helpers ----------

    private IQueryable<Movie> AvailableOfGenre(Guid genreId)
        => movies.Query().Where(m => m.GenreId == genreId && m.IsAvailable);

    // ThenBy(Id): stable order between movies with the same name or genre,
    // otherwise a movie could appear on two pages, or on none.
    private static IQueryable<Movie> Sort(IQueryable<Movie> query, string? sortOrder) => sortOrder switch
    {
        "name"       => query.OrderBy(m => m.Name).ThenBy(m => m.Id),
        "name_desc"  => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
        "genre"      => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Id),
        "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Id),
        _            => query.OrderBy(m => m.Id)   // default, and any unknown value
    };

    private static async Task<PagedResult<T>> ToPageAsync<T>(IQueryable<T> query, int page, int pageSize)
    {
        // Values come from the URL: never trust them (pageSize=1000000 would load the whole table).
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<T>(items, page, pageSize, totalPages);
    }
}
