using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TP2.Data;
using TP2.Models;

namespace TP2.Services;

public record RentalResult(bool Success, string? Error = null);

public class RentalService
{
    private readonly CatalogDbContext _catalog;
    private readonly RentalDbContext _rental;
    private readonly ILogger<RentalService> _logger;

    public RentalService(CatalogDbContext catalog, RentalDbContext rental, ILogger<RentalService> logger)
    {
        _catalog = catalog;
        _rental = rental;
        _logger = logger;
    }

    public async Task<List<SelectListItem>> GetCustomerOptionsAsync()
    {
        return await _rental.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Text = c.Name, Value = c.Id.ToString() })
            .ToListAsync();
    }

    public async Task<RentalResult> RentMovieAsync(int movieId, int customerId)
    {
        if (!await _rental.Customers.AnyAsync(c => c.Id == customerId))
            return new RentalResult(false, "Client introuvable.");

        if (!await _catalog.movies!.AnyAsync(m => m.Id == movieId))
            return new RentalResult(false, "Film introuvable.");

        // Réservation atomique : UPDATE movies SET IsAvailable = 0 WHERE Id = @id AND IsAvailable = 1
        var reserved = await _catalog.movies!
            .Where(m => m.Id == movieId && m.IsAvailable)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, false));

        if (reserved == 0)
            return new RentalResult(false, "Ce film n'est plus disponible.");

        try
        {
            _rental.Rentals.Add(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rental.SaveChangesAsync();
            return new RentalResult(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Échec de l'insertion du Rental pour le film {MovieId}", movieId);

            // Compensation : on remet le film à disposition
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
}