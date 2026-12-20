using Microsoft.AspNetCore.Identity;
using TP2.Models;

namespace TP2.Data;

public static class IdentitySeeder
{
    public static readonly string[] Roles = { "Admin", "Customer" };

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("IdentitySeeder");
        var config = sp.GetRequiredService<IConfiguration>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        // 1. Roles, if absent
        foreach (var role in Roles)
        {
            if (await roleManager.RoleExistsAsync(role)) continue;
            var created = await roleManager.CreateAsync(new IdentityRole(role));
            if (!created.Succeeded)
                logger.LogError("Role {Role} not created: {Errors}", role,
                    string.Join(", ", created.Errors.Select(e => e.Description)));
        }

        // 2. Users created before roles existed get the Customer role.
        //    Done BEFORE the admin section so an admin-seeding problem can never block it.
        foreach (var u in userManager.Users.ToList())
            if (!(await userManager.GetRolesAsync(u)).Any())
                await userManager.AddToRoleAsync(u, "Customer");

        // 3. Admin account, if absent. The password comes from configuration
        //    (User Secrets in development, environment variable elsewhere).
        var email = config["SeedAdmin:Email"];
        var password = config["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("SeedAdmin:Email / SeedAdmin:Password not configured: no admin account seeded.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin == null)
        {
            admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, City = "Tunis" };
            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                logger.LogError("Admin not created: {Errors}",
                    string.Join(", ", result.Errors.Select(e => e.Description)));   // never log the password
                return;
            }
        }
        if (!await userManager.IsInRoleAsync(admin, "Admin"))
            await userManager.AddToRoleAsync(admin, "Admin");
    }
}