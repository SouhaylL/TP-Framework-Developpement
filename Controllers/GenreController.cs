using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using TP2.Models;
using TP2.Services;

namespace TP2.Controllers
{
    [Authorize(Roles = "Admin")]
    public class GenreController : Controller
    {
        private readonly IGenreService _genres;
        public GenreController(IGenreService genres) => _genres = genres;

        [AllowAnonymous]
        public async Task<IActionResult> Index() => View(await _genres.GetAllAsync());

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name")] Genre genre)
        {
            if (!ModelState.IsValid) return View(genre);
            await _genres.CreateAsync(genre);
            return RedirectToAction(nameof(Index));
        }
    }
}