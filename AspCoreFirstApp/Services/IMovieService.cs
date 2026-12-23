using AspCoreFirstApp.Models;
using AspCoreFirstApp.ViewModels;

namespace AspCoreFirstApp.Services;

public interface IMovieService
{
    // Catalog management
    Task<PagedResult<Movie>> GetPageAsync(string? sortOrder, int page, int pageSize);
    Task<Movie?> GetWithGenreAsync(int id);
    Task CreateAsync(string name, Guid genreId);
    Task<ServiceResult> UpdateAsync(int id, string name, Guid genreId);
    Task<ServiceResult> DeleteAsync(int id);

    // LINQ queries 1 to 7
    Task<List<MovieListItemVm>> GetByGenreNameAsync(string genreName);
    Task<List<MovieListItemVm>> GetAllOrderedAsync();
    Task<List<MovieListItemVm>> GetByGenreIdAsync(Guid genreId);
    Task<PagedResult<MovieListItemVm>> GetAvailableByGenreAsync(Guid genreId, string? sortOrder, int page, int pageSize);
    Task<List<MovieListItemVm>> GetMovieListAsync();
    Task<List<GenreCountVm>> GetMovieCountByGenreAsync();
    Task<List<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);

    // SQL of query 4, correct version then ToList() too early
    string GetPaginationSql(Guid genreId, int page, int pageSize);
    string GetEarlyToListSql(Guid genreId);
    List<MovieListItemVm> GetAvailableByGenreEarlyToList(Guid genreId, int page, int pageSize);
}
