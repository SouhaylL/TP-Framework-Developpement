using TP2.Models;
using TP2.Services;
using TP2.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace TP2.Controllers
{
    public class MovieController : Controller
    {
        private readonly CatalogDbContext _db;
        private readonly IRentalService _rentalService;
        private readonly ReviewService _reviewService;

        public MovieController(CatalogDbContext db, IRentalService rentalService, ReviewService reviewService)
        {
            _db = db;
            _rentalService = rentalService;
            _reviewService = reviewService;
        }

        private void LoadGenres(Guid? selected = null)
        {
            ViewBag.GenreId = new SelectList(_db.genres.AsNoTracking().OrderBy(g => g.Name), "Id", "Name", selected);
        }

        // GET: /Movie/Index ou simplement /Movie
        [Route("Movie")]
        [Route("Movie/Index")]
        public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
        {
            // Liens de tri : un second clic inverse l'ordre
            ViewBag.CurrentSort = sortOrder;
            ViewBag.IdSort = (string.IsNullOrEmpty(sortOrder) || sortOrder == "id") ? "id_desc" : "id";
            ViewBag.NameSort = sortOrder == "name" ? "name_desc" : "name";
            ViewBag.GenreSort = sortOrder == "genre" ? "genre_desc" : "genre";

            // Include(Genre) : la vue affiche le nom du genre et non son Guid
            var query = _db.movies!.Include(m => m.Genre).AsNoTracking();

            query = sortOrder switch
            {
                "id_desc"    => query.OrderByDescending(m => m.Id),
                "name"       => query.OrderBy(m => m.Name),
                "name_desc"  => query.OrderByDescending(m => m.Name),
                "genre"      => query.OrderBy(m => m.Genre!.Name),
                "genre_desc" => query.OrderByDescending(m => m.Genre!.Name),
                _            => query.OrderBy(m => m.Id)
            };

            // Pagination
            if (pageSize < 1) pageSize = 5;
            var total = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(total / (double)pageSize);
            if (page < 1) page = 1;
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var movies = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = totalPages;

            return View(movies);
        }

        // CREATE
        public IActionResult Create()
        {
            LoadGenres();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
        {
            if (!ModelState.IsValid)
            {
                LoadGenres(movie.GenreId);
                return View(movie);
            }

            movie.IsAvailable = true;   // non saisi par l'utilisateur
            _db.movies!.Add(movie);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // EDIT
        public async Task<IActionResult> Edit(int id)
        {
            var movie = await _db.movies!.FindAsync(id);
            if (movie == null) return NotFound();
            LoadGenres(movie.GenreId);
            return View(movie);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie movie)
        {
            if (id != movie.Id) return NotFound();
            if (!ModelState.IsValid)
            {
                LoadGenres(movie.GenreId);
                return View(movie);
            }

            // On recharge l'entité et on ne modifie que Name et GenreId.
            // Avec _db.Update(movie), IsAvailable (non posté, donc true par défaut)
            // aurait écrasé l'état réel d'un film déjà loué.
            var existing = await _db.movies!.FindAsync(id);
            if (existing == null) return NotFound();

            existing.Name = movie.Name;
            existing.GenreId = movie.GenreId;
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // DELETE
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await _db.movies!.Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);
            if (movie == null) return NotFound();
            return View(movie);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var movie = await _db.movies!.FindAsync(id);
            if (movie != null)
            {
                _db.movies.Remove(movie);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // ByRelease
        [Route("Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}")]
        public IActionResult ByRelease(int year, int? month)
        {
            return Content($"Year: {year}, Month: {month?.ToString() ?? "N/A"}");
        }

        // DETAILS : film (SQL) + avis et moyenne (MongoDB) + clients (base de location)
        [Route("Movie/Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var movie = await _db.movies!
                .AsNoTracking()
                .Include(m => m.Genre)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (movie == null) return NotFound();

            var (average, count) = await _reviewService.GetStatsAsync(id);

            var vm = new MovieDetailsViewModel
            {
                Movie = movie,
                Customers = await _rentalService.GetCustomerOptionsAsync(),
                Reviews = await _reviewService.GetByMovieAsync(id),
                AverageRating = average,
                ReviewCount = count
            };
            return View(vm);
        }

        // RENT : location (modifie les deux bases via RentalService)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rent(int id, int customerId)
        {
            var result = await _rentalService.RentMovieAsync(id, customerId);

            if (result.Success)
                TempData["Success"] = "Location enregistrée.";
            else
                TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}