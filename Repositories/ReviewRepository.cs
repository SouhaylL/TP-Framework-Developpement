using MongoDB.Driver;
using TP2.Models;

namespace TP2.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewRepository(IMongoDatabase db)
    {
        _reviews = db.GetCollection<Review>("reviews");
    }

    public async Task<IReadOnlyList<Review>> GetByMovieAsync(int movieId) =>
        await _reviews.Find(r => r.MovieId == movieId)
                      .SortByDescending(r => r.CreatedAt)
                      .ToListAsync();

    public Task AddAsync(Review review) => _reviews.InsertOneAsync(review);

    // Agrégation exécutée par MongoDB : on ne rapatrie pas tous les avis
    public async Task<(double? Average, int Count)> GetStatsAsync(int movieId)
    {
        var stats = await _reviews.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Avg = g.Average(x => x.Rating), Count = g.Count() })
            .FirstOrDefaultAsync();

        return stats == null ? (null, 0) : (stats.Avg, stats.Count);
    }
}