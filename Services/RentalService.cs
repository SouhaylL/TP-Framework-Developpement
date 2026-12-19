using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TP2.Data;
using TP2.Models;
using TP2.Repositories;
using TP2.ViewModels;

namespace TP2.Services;

public record RentalResult(bool Success, string? Error = null);

public class RentalService : IRentalService
{
    private readonly CatalogDbContext _catalog;
    private readonly RentalDbContext _rental;
    private readonly ILogger<RentalService> _logger;
    private readonly IGenericRepository<Rental> _rentals;
    private readonly IGenericRepository<Customer> _customers;
    private readonly IMovieRepository _movies;

    public RentalService(
        CatalogDbContext catalog, RentalDbContext rental, ILogger<RentalService> logger,
        IGenericRepository<Rental> rentals, IGenericRepository<Customer> customers,
        IMovieRepository movies)
    {
        _catalog = catalog;
        _rental = rental;
        _logger = logger;
        _rentals = rentals;
        _customers = customers;
        _movies = movies;
    }

    // ---------- TP3 (inchangé) ----------

    public async Task<List<SelectListItem>> GetCustomerOptionsAsync() =>
        await _rental.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
            .ToListAsync();

    public async Task<RentalResult> RentMovieAsync(int movieId, int customerId)
    {
        if (!await _rental.Customers.AnyAsync(c => c.Id == customerId))
            return new RentalResult(false, "Client introuvable.");

        if (!await _catalog.movies!.AnyAsync(m => m.Id == movieId))
            return new RentalResult(false, "Film introuvable.");

        var reserved = await _catalog.movies!
            .Where(m => m.Id == movieId && m.IsAvailable)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, false));

        if (reserved == 0)
            return new RentalResult(false, "Ce film n'est plus disponible.");

        try
        {
            _rental.Rentals.Add(new Rental { MovieId = movieId, CustomerId = customerId, RentedAt = DateTime.UtcNow });
            await _rental.SaveChangesAsync();
            return new RentalResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Échec de l'insertion du Rental pour le film {MovieId}", movieId);
            try
            {
                await _catalog.movies!
                    .Where(m => m.Id == movieId)
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, true));
                return new RentalResult(false, "La location a échoué. Le film a été remis à disposition, réessayez.");
            }
            catch (Exception compEx)
            {
                _logger.LogCritical(compEx, "Compensation échouée : le film {MovieId} reste indisponible sans location", movieId);
                return new RentalResult(false, "La location a échoué et le film est resté bloqué. Contactez l'administrateur.");
            }
        }
    }

    // ---------- I.5 ----------

    // 9. Les n dernières locations d'un client
    public async Task<IReadOnlyList<RentalSummaryVm>> GetLastRentalsAsync(int customerId, int n)
    {
        if (n < 1) return Array.Empty<RentalSummaryVm>();

        return await _rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ThenByDescending(r => r.Id)           // départage deux locations à la même seconde
            .Take(n)
            .Select(r => new RentalSummaryVm { RentalId = r.Id, MovieId = r.MovieId, RentedAt = r.RentedAt })
            .ToListAsync();
    }

    // 10. Films les plus loués, avec leur titre : deux contextes, donc deux requêtes
    public async Task<IReadOnlyList<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        if (top < 1) return Array.Empty<MostRentedMovieVm>();

        // Requête 1 (base de location) : GroupBy et Count exécutés par MySQL
        var ranking = await _rentals.Query()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.MovieId)
            .Take(top)
            .ToListAsync();

        if (ranking.Count == 0) return Array.Empty<MostRentedMovieVm>();

        // Requête 2 (catalogue) : un seul IN pour tous les titres, jamais une requête par film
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

    // 11. Films jamais loués : liste des Id loués (base de location), puis NOT IN (catalogue)
    public async Task<IReadOnlyList<MovieListItemVm>> GetNeverRentedMoviesAsync()
    {
        var rentedIds = await _rentals.Query()
            .Select(r => r.MovieId)
            .Distinct()
            .ToListAsync();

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

    // 12. Moyenne du nombre de locations par client (les clients sans location comptent pour 0)
    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        var counts = await _customers.Query()
            .Select(c => c.Rentals.Count())
            .ToListAsync();

        return counts.Count == 0 ? 0 : counts.Average();
    }
    // I.6 : un historique qui traverse deux bases = deux requêtes, rapprochées en mémoire
    public async Task<IReadOnlyList<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        // Requête 1 (base de location) : les locations du client, les plus récentes d'abord
        var rentals = await _rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ThenByDescending(r => r.Id)
            .Select(r => new { r.Id, r.MovieId, r.RentedAt })
            .ToListAsync();

        if (rentals.Count == 0) return Array.Empty<RentalHistoryItemVm>();

        // Requête 2 (catalogue) : UNE seule requête WHERE Id IN (...) pour tous les titres
        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        var titles = await _movies.Query()
            .Where(m => movieIds.Contains(m.Id))
            .Select(m => new { m.Id, m.Name })
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        // Rapprochement en mémoire (LINQ to Objects), sans aucun accès à la base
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
}