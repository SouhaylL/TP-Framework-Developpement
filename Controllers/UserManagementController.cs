using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TP2.Models;
using TP2.ViewModels;

namespace TP2.Controllers;

[Authorize(Roles = "Admin")]
public class UserManagementController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserManagementController(UserManager<ApplicationUser> userManager) => _userManager = userManager;

    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync();

        var items = new List<UserListItemVm>();
        foreach (var u in users)
        {
            var roles = await _userManager.GetRolesAsync(u);   // one query per user: acceptable for a small admin list
            items.Add(new UserListItemVm(u.Email, u.City, string.Join(", ", roles)));
        }
        return View(items);
    }
}