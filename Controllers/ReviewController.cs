using Microsoft.AspNetCore.Mvc;
using TP2.Models;
using TP2.Services;
using TP2.ViewModels;

namespace TP2.Controllers
{
    public class ReviewController : Controller
    {
        private readonly IReviewService _reviews;
        public ReviewController(IReviewService reviews) => _reviews = reviews;

        [Route("Review/ByMovie/{movieId:int}")]
        public async Task<IActionResult> ByMovie(int movieId) =>
            Json(await _reviews.GetByMovieAsync(movieId));

        [Route("Review/Average/{movieId:int}")]
        public async Task<IActionResult> Average(int movieId)
        {
            var (average, count) = await _reviews.GetStatsAsync(movieId);
            return Json(new { movieId, average, count });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReviewInput input)
        {
            if (!ModelState.IsValid)
            {
                TempData["ReviewError"] = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return RedirectToAction("Details", "Movie", new { id = input.MovieId });
            }

            var result = await _reviews.AddReviewAsync(input);
            if (result.Success) TempData["ReviewSuccess"] = "Merci pour votre avis.";
            else TempData["ReviewError"] = result.Error;

            return RedirectToAction("Details", "Movie", new { id = input.MovieId });
        }
    }
}