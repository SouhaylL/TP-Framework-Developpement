using TP2.Models;
using TP2.ViewModels;

namespace TP2.Services;

public interface IMovieService
{
    Task<IReadOnlyList<Movie>> GetMoviesByGenreNameAsync(string genreName);   
    Task<IReadOnlyList<Movie>> GetAllOrderedAsync();                          
    Task<IReadOnlyList<Movie>> GetByGenreIdAsync(Guid genreId);                
    Task<PagedResult<Movie>> GetAvailableByGenrePagedAsync(                    
        Guid genreId, string? sortOrder, int page, int pageSize);
}