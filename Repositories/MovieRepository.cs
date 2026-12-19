using Microsoft.EntityFrameworkCore;
using TP2.Data;
using TP2.Models;

namespace TP2.Repositories;

public class MovieRepository : GenericRepository<Movie>, IMovieRepository
{
    public MovieRepository(CatalogDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Movie>> GetByGenreAsync(Guid genreId) =>
        await _set.AsNoTracking()
                  .Include(m => m.Genre)          // eager loading
                  .Where(m => m.GenreId == genreId)
                  .ToListAsync();

    public async Task<IReadOnlyList<Movie>> GetAvailableAsync() =>
        await _set.AsNoTracking()
                  .Include(m => m.Genre)
                  .Where(m => m.IsAvailable)
                  .ToListAsync();
    public async Task<bool> TryReserveAsync(int movieId) =>
    await _set.Where(m => m.Id == movieId && m.IsAvailable)
              .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, false)) == 1;

    public async Task ReleaseAsync(int movieId) =>
        await _set.Where(m => m.Id == movieId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, true));
}