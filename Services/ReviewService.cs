using MongoDB.Driver;
using TP2.Models;

namespace TP2.Services;

public class ReviewService
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewService(IMongoDatabase db)
    {
        _reviews = db.GetCollection<Review>("reviews");
    }

    public async Task<List<Review>> GetByMovieAsync(int movieId) =>
        await _reviews.Find(r => r.MovieId == movieId)
                      .SortByDescending(r => r.CreatedAt)
                      .ToListAsync();

    public Task AddAsync(Review review) => _reviews.InsertOneAsync(review);

    public async Task<(double? Average, int Count)> GetStatsAsync(int movieId)
    {
        var stats = await _reviews.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Avg = g.Average(x => x.Rating), Count = g.Count() })
            .FirstOrDefaultAsync();

        if (stats == null) return (null, 0);
        return (stats.Avg, stats.Count);
    }
}