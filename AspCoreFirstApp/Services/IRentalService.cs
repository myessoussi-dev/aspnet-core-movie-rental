using AspCoreFirstApp.ViewModels;

namespace AspCoreFirstApp.Services;

public interface IRentalService
{
    Task<ServiceResult> RentAsync(int movieId, int customerId);

    // Two databases: every method below needs one query per context (question Q4)
    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);

    // null if the rental does not exist OR belongs to another customer (question Q11)
    Task<RentalHistoryItemVm?> GetRentalAsync(int rentalId, int customerId);

    Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n);
    Task<List<MovieRentalCountVm>> GetMostRentedMoviesAsync(int top);
    Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync();
    Task<double> GetAverageRentalsPerCustomerAsync();
}
