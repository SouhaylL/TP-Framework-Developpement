using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using TP2.Models;

namespace TP2.Controllers
{
    public class ReviewController : Controller
    {
        private readonly IMongoCollection<Review> _reviews;

        public ReviewController(IMongoDatabase db)
        {
            _reviews = db.GetCollection<Review>("reviews");
        }

        // Tous les avis d'un film (JSON)
        [Route("Review/ByMovie/{movieId:int}")]
        public async Task<IActionResult> ByMovie(int movieId)
        {
            var list = await _reviews.Find(r => r.MovieId == movieId).ToListAsync();
            return Json(list);
        }
    }
}