using TP2.Models;

namespace TP2.Repositories;

public interface IMovieRepository : IGenericRepository<Movie>
{
    Task<IReadOnlyList<Movie>> GetByGenreAsync(Guid genreId);
    Task<IReadOnlyList<Movie>> GetAvailableAsync();
}