using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TP2.Data;
using TP2.Models;
using TP2.Services;

namespace TP2.Controllers
{
    public class ReviewController : Controller
    {
        private readonly ReviewService _reviews;
        private readonly CatalogDbContext _catalog;
        private readonly RentalDbContext _rental;

        public ReviewController(ReviewService reviews, CatalogDbContext catalog, RentalDbContext rental)
        {
            _reviews = reviews;
            _catalog = catalog;
            _rental = rental;
        }

        // Tous les avis d'un film (JSON)
        [Route("Review/ByMovie/{movieId:int}")]
        public async Task<IActionResult> ByMovie(int movieId) =>
            Json(await _reviews.GetByMovieAsync(movieId));

        // Moyenne des notes d'un film (JSON)
        [Route("Review/Average/{movieId:int}")]
        public async Task<IActionResult> Average(int movieId)
        {
            var (average, count) = await _reviews.GetStatsAsync(movieId);
            return Json(new { movieId, average, count });
        }

        // Insertion d'un avis
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReviewInput input)
        {
            // MongoDB n'a pas de clé étrangère : c'est à nous de vérifier les références
            if (!await _catalog.movies!.AnyAsync(m => m.Id == input.MovieId))
                return NotFound();

            string? error = null;
            if (!ModelState.IsValid)
                error = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            else if (!await _rental.Customers.AnyAsync(c => c.Id == input.CustomerId))
                error = "Client introuvable.";

            if (error != null)
            {
                TempData["ReviewError"] = error;
                return RedirectToAction("Details", "Movie", new { id = input.MovieId });
            }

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

            // Champ facultatif : seuls les avis concernés ont cette clé
            if (input.Spoiler)
                review.Extra = new Dictionary<string, object> { ["spoiler"] = true };

            await _reviews.AddAsync(review);

            TempData["ReviewSuccess"] = "Merci pour votre avis.";
            return RedirectToAction("Details", "Movie", new { id = input.MovieId });
        }
    }
}