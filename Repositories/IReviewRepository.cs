using TP2.Models;

namespace TP2.Repositories;

public interface IReviewRepository
{
    Task<IReadOnlyList<Review>> GetByMovieAsync(int movieId);
    Task AddAsync(Review review);
    Task<(double? Average, int Count)> GetStatsAsync(int movieId);
}