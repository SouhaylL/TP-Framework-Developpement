using Microsoft.AspNetCore.Mvc.Rendering;
using TP2.ViewModels;

namespace TP2.Services;

public interface IRentalService
{
    Task<List<SelectListItem>> GetCustomerOptionsAsync();
    Task<RentalResult> RentMovieAsync(int movieId, int customerId);

    Task<IReadOnlyList<RentalSummaryVm>> GetLastRentalsAsync(int customerId, int n);   // 9
    Task<IReadOnlyList<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);          // 10
    Task<IReadOnlyList<MovieListItemVm>> GetNeverRentedMoviesAsync();                  // 11
    Task<double> GetAverageRentalsPerCustomerAsync();                                  // 12
    Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);
    Task<RentalDetailsVm?> GetRentalDetailsAsync(int rentalId, int customerId);
}