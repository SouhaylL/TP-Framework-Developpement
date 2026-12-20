using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using TP2.Models;
using TP2.Services;

namespace TP2.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CustomerController : Controller
    {
        private readonly ICustomerService _customers;
        public CustomerController(ICustomerService customers) => _customers = customers;

        public async Task<IActionResult> Index() =>
            View(await _customers.GetCustomersWithMembershipAsync());

        [Route("Customer/Light")]
        public async Task<IActionResult> IndexLight() =>
            View(await _customers.GetCustomerListAsync());

        public async Task<IActionResult> Create()
        {
            ViewBag.Memberships = await _customers.GetMembershipOptionsAsync();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Customer c)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Memberships = await _customers.GetMembershipOptionsAsync();
                ViewBag.Errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return View(c);
            }
            await _customers.CreateAsync(c);
            return RedirectToAction(nameof(Index));
        }
    }
}