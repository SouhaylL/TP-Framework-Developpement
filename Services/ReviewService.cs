using Microsoft.EntityFrameworkCore;
using TP2.Models;
using TP2.Repositories;
using TP2.ViewModels;

namespace TP2.Services;

public record ReviewResult(bool Success, string? Error = null);

public interface IReviewService
{
    Task<IReadOnlyList<Review>> GetByMovieAsync(int movieId);
    Task<(double? Average, int Count)> GetStatsAsync(int movieId);
    Task<ReviewResult> AddReviewAsync(ReviewInput input);
}

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviews;
    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Customer> _customers;

    public ReviewService(IReviewRepository reviews, IMovieRepository movies, IGenericRepository<Customer> customers)
    {
        _reviews = reviews;
        _movies = movies;
        _customers = customers;
    }

    public Task<IReadOnlyList<Review>> GetByMovieAsync(int movieId) => _reviews.GetByMovieAsync(movieId);
    public Task<(double? Average, int Count)> GetStatsAsync(int movieId) => _reviews.GetStatsAsync(movieId);

    public async Task<ReviewResult> AddReviewAsync(ReviewInput input)
    {
        // MongoDB n'a pas de clé étrangère : la cohérence est vérifiée ici, dans le service
        if (!await _movies.Query().AnyAsync(m => m.Id == input.MovieId))
            return new ReviewResult(false, "Film introuvable.");
        if (!await _customers.Query().AnyAsync(c => c.Id == input.CustomerId))
            return new ReviewResult(false, "Client introuvable.");

        var review = new Review
        {
            MovieId = input.MovieId,
            CustomerId = input.CustomerId,
            Rating = input.Rating,
            Comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim(),
            Tags = (input.Tags ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList()
        };

        if (input.Spoiler)
            review.Extra = new Dictionary<string, object> { ["spoiler"] = true };

        await _reviews.AddAsync(review);
        return new ReviewResult(true);
    }
}