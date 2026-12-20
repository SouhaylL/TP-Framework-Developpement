using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TP2.Models;
using TP2.Repositories;
using TP2.ViewModels;

namespace TP2.Services;

public record RentalResult(bool Success, string? Error = null);

public class RentalService : IRentalService
{
    private readonly IGenericRepository<Rental> _rentals;
    private readonly IGenericRepository<Customer> _customers;
    private readonly IMovieRepository _movies;
    private readonly IRentalUnitOfWork _rentalUow;
    private readonly ILogger<RentalService> _logger;

    public RentalService(IGenericRepository<Rental> rentals, IGenericRepository<Customer> customers,
        IMovieRepository movies, IRentalUnitOfWork rentalUow, ILogger<RentalService> logger)
    {
        _rentals = rentals;
        _customers = customers;
        _movies = movies;
        _rentalUow = rentalUow;
        _logger = logger;
    }

    public async Task<List<SelectListItem>> GetCustomerOptionsAsync() =>
        await _customers.Query()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
            .ToListAsync();

    public async Task<RentalResult> RentMovieAsync(int movieId, int customerId)
    {
        if (!await _customers.Query().AnyAsync(c => c.Id == customerId))
            return new RentalResult(false, "Client introuvable.");
        if (!await _movies.Query().AnyAsync(m => m.Id == movieId))
            return new RentalResult(false, "Film introuvable.");

        // Business rule: a customer cannot rent the same movie twice
        if (await _rentals.Query().AnyAsync(r => r.CustomerId == customerId && r.MovieId == movieId))
            return new RentalResult(false, "Vous avez déjà loué ce film.");

        // Réservation atomique dans le catalogue (concurrence optimiste)
        if (!await _movies.TryReserveAsync(movieId))
            return new RentalResult(false, "Ce film n'est plus disponible.");

        try
        {
            await _rentals.AddAsync(new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow });
            await _rentalUow.SaveChangesAsync();
            return new RentalResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Échec de l'insertion du Rental pour le film {MovieId}", movieId);
            try
            {
                await _movies.ReleaseAsync(movieId);   // compensation
                return new RentalResult(false, "La location a échoué. Le film a été remis à disposition, réessayez.");
            }
            catch (Exception compEx)
            {
                _logger.LogCritical(compEx, "Compensation échouée : le film {MovieId} reste indisponible sans location", movieId);
                return new RentalResult(false, "La location a échoué et le film est resté bloqué. Contactez l'administrateur.");
            }
        }
    }

    // 9. Les n dernières locations d'un client
    public async Task<IReadOnlyList<RentalSummaryVm>> GetLastRentalsAsync(int customerId, int n)
    {
        if (n < 1) return Array.Empty<RentalSummaryVm>();
        return await _rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ThenByDescending(r => r.Id)
            .Take(n)
            .Select(r => new RentalSummaryVm { RentalId = r.Id, MovieId = r.MovieId, RentedAt = r.RentedAt })
            .ToListAsync();
    }

    // 10. Films les plus loués : deux contextes, donc deux requêtes
    public async Task<IReadOnlyList<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        if (top < 1) return Array.Empty<MostRentedMovieVm>();

        var ranking = await _rentals.Query()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.MovieId)
            .Take(top)
            .ToListAsync();

        if (ranking.Count == 0) return Array.Empty<MostRentedMovieVm>();

        var ids = ranking.Select(x => x.MovieId).ToList();
        var titles = await _movies.Query()
            .Where(m => ids.Contains(m.Id))
            .Select(m => new { m.Id, m.Name })
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return ranking
            .Select(x => new MostRentedMovieVm
            {
                MovieId = x.MovieId,
                Title = titles.TryGetValue(x.MovieId, out var t) && t != null ? t : "(film supprimé)",
                RentalCount = x.Count
            })
            .ToList();
    }

    // 11. Films jamais loués
    public async Task<IReadOnlyList<MovieListItemVm>> GetNeverRentedMoviesAsync()
    {
        var rentedIds = await _rentals.Query().Select(r => r.MovieId).Distinct().ToListAsync();

        return await _movies.Query()
            .Where(m => !rentedIds.Contains(m.Id))
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm
            {
                Name = m.Name ?? "",
                GenreName = m.Genre!.Name ?? "",
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();
    }

    // 12. Moyenne du nombre de locations par client
    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        var counts = await _customers.Query().Select(c => c.Rentals.Count()).ToListAsync();
        return counts.Count == 0 ? 0 : counts.Average();
    }

    // I.6 : historique d'un client (deux contextes, deux requêtes)
    public async Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        var rentals = await _rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ThenByDescending(r => r.Id)
            .Select(r => new { r.Id, r.MovieId, r.RentedAt })
            .ToListAsync();

        if (rentals.Count == 0) return Array.Empty<RentalHistoryItemVm>();

        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        var titles = await _movies.Query()
            .Where(m => movieIds.Contains(m.Id))
            .Select(m => new { m.Id, m.Name })
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return rentals
            .Select(r => new RentalHistoryItemVm
            {
                RentalId = r.Id,
                MovieId = r.MovieId,
                Title = titles.TryGetValue(r.MovieId, out var t) && t != null ? t : "(film supprimé)",
                RentedAt = r.RentedAt
            })
            .ToList();
    }
    // Ownership check in the query itself: a rental of another customer is simply "not found"
    public async Task<RentalDetailsVm?> GetRentalDetailsAsync(int rentalId, int customerId)
    {
        var r = await _rentals.Query()
            .Where(x => x.Id == rentalId && x.CustomerId == customerId)
            .Select(x => new
            {
                x.Id, x.MovieId, x.RentedAt,
                CustomerName = x.Customer!.Name,
                CustomerEmail = x.Customer.Email
            })
            .FirstOrDefaultAsync();
        if (r == null) return null;

        var title = await _movies.Query()
            .Where(m => m.Id == r.MovieId).Select(m => m.Name).FirstOrDefaultAsync();

        return new RentalDetailsVm
        {
            RentalId = r.Id,
            MovieId = r.MovieId,
            Title = title ?? "(film supprimé)",
            RentedAt = r.RentedAt,
            CustomerName = r.CustomerName,
            CustomerEmail = r.CustomerEmail
        };
    }
}