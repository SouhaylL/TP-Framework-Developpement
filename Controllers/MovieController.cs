using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using TP2.Models;
using TP2.Services;
using TP2.ViewModels;

namespace TP2.Controllers
{
    public class MovieController : Controller
    {
        private readonly IMovieService _movies;
        private readonly IGenreService _genres;
        private readonly IRentalService _rentalService;
        private readonly IReviewService _reviewService;

        public MovieController(IMovieService movies, IGenreService genres,
            IRentalService rentalService, IReviewService reviewService)
        {
            _movies = movies;
            _genres = genres;
            _rentalService = rentalService;
            _reviewService = reviewService;
        }

        private async Task LoadGenresAsync(Guid? selected = null) =>
            ViewBag.GenreId = new SelectList(await _genres.GetAllAsync(), "Id", "Name", selected);

        [AllowAnonymous]
        [Route("Movie")]
        [Route("Movie/Index")]
        public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
        {
            ViewBag.CurrentSort = sortOrder;
            ViewBag.IdSort = (string.IsNullOrEmpty(sortOrder) || sortOrder == "id") ? "id_desc" : "id";
            ViewBag.NameSort = sortOrder == "name" ? "name_desc" : "name";
            ViewBag.GenreSort = sortOrder == "genre" ? "genre_desc" : "genre";

            var result = await _movies.GetPagedAsync(sortOrder, page, pageSize);
            ViewBag.Page = result.Page;
            ViewBag.PageSize = result.PageSize;
            ViewBag.TotalPages = result.TotalPages;
            return View(result.Items);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            await LoadGenresAsync();
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
        {
            if (!ModelState.IsValid)
            {
                await LoadGenresAsync(movie.GenreId);
                return View(movie);
            }
            await _movies.CreateAsync(movie);
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var movie = await _movies.GetByIdAsync(id);
            if (movie == null) return NotFound();
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie movie)
        {
            if (id != movie.Id) return NotFound();
            if (!ModelState.IsValid)
            {
                await LoadGenresAsync(movie.GenreId);
                return View(movie);
            }
            if (!await _movies.UpdateAsync(id, movie.Name, movie.GenreId)) return NotFound();
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await _movies.GetByIdAsync(id);
            if (movie == null) return NotFound();
            return View(movie);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _movies.DeleteAsync(id);
            return RedirectToAction(nameof(Index));
        }

        [AllowAnonymous]
        [Route("Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}")]
        public IActionResult ByRelease(int year, int? month) =>
            Content($"Year: {year}, Month: {month?.ToString() ?? "N/A"}");

        [AllowAnonymous]
        [Route("Movie/Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var movie = await _movies.GetByIdAsync(id);
            if (movie == null) return NotFound();

            var (average, count) = await _reviewService.GetStatsAsync(id);
            var vm = new MovieDetailsViewModel
            {
                Movie = movie,
                Customers = await _rentalService.GetCustomerOptionsAsync(),
                Reviews = (await _reviewService.GetByMovieAsync(id)).ToList(),
                AverageRating = average,
                ReviewCount = count
            };
            return View(vm);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rent(int id, int customerId)
        {
            var result = await _rentalService.RentMovieAsync(id, customerId);
            if (result.Success) TempData["Success"] = "Location enregistrée.";
            else TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}