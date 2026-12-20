using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TP2.Models;
using TP2.Services;
using TP2.ViewModels;

namespace TP2.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUserCustomerService _userCustomers;
    private readonly IRentalService _rentals;

    public RentalController(UserManager<ApplicationUser> userManager,
        IUserCustomerService userCustomers, IRentalService rentals)
    {
        _userManager = userManager;
        _userCustomers = userCustomers;
        _rentals = rentals;
    }

    // POST /Rental/Louer/{movieId}
    [HttpPost("Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        // Same lookup as GetUserId(User), but returns the entity: we need its CustomerId
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        // The customer comes from the logged-in user, never from the form.
        // Also repairs a missing link (user registered before II.2, or a failed second write).
        var customerId = await _userCustomers.EnsureCustomerAsync(user);
        if (customerId is null)
        {
            TempData["Error"] = "Votre profil client n'a pas pu être préparé. Réessayez dans un instant.";
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        var result = await _rentals.RentMovieAsync(movieId, customerId.Value);
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        TempData["Success"] = "Location enregistrée.";
        return RedirectToAction(nameof(MesLocations));
    }

    // GET /Rental/MesLocations : only the current user's rentals
    [HttpGet]
    public async Task<IActionResult> MesLocations()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user?.CustomerId is not int customerId)
            return View(Array.Empty<RentalHistoryItemVm>());   // no customer yet = no rentals

        return View(await _rentals.GetRentalHistoryAsync(customerId));
    }
    // GET /Rental/Details/{id} : only the current user's own rentals
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user?.CustomerId is not int customerId) return NotFound();   // no customer = no rentals

        var vm = await _rentals.GetRentalDetailsAsync(id, customerId);
        if (vm == null) return NotFound();   // does not exist OR belongs to someone else: same answer
        return View(vm);
    }
}