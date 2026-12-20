using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TP2.Models;
using TP2.Repositories;

namespace TP2.Services;

public interface IUserCustomerService
{
    /// Returns the CustomerId linked to the user, creating it if needed. Never throws.
    Task<int?> EnsureCustomerAsync(ApplicationUser user);
}

public class UserCustomerService : IUserCustomerService
{
    private const int DefaultMembershipTypeId = 1;   // "Standard" (seed)

    private readonly IGenericRepository<Customer> _customers;
    private readonly IRentalUnitOfWork _rentalUow;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ILogger<UserCustomerService> _logger;

    public UserCustomerService(IGenericRepository<Customer> customers, IRentalUnitOfWork rentalUow,
        UserManager<ApplicationUser> users, ILogger<UserCustomerService> logger)
    {
        _customers = customers;
        _rentalUow = rentalUow;
        _users = users;
        _logger = logger;
    }

    public async Task<int?> EnsureCustomerAsync(ApplicationUser user)
    {
        try
        {
            // 1. Already linked and the customer still exists
            if (user.CustomerId is int linked &&
                await _customers.Query().AnyAsync(c => c.Id == linked))
                return linked;

            // 2. Orphan from an earlier partial failure: reuse it (same e-mail)
            var customer = string.IsNullOrEmpty(user.Email)
                ? null
                : await _customers.Query().FirstOrDefaultAsync(c => c.Email == user.Email);

            // 3. Otherwise create it
            if (customer == null)
            {
                var name = user.Email ?? user.UserName ?? "Client";
                customer = new Customer
                {
                    Name = name.Length > 100 ? name[..100] : name,
                    Email = user.Email,
                    MembershipTypeId = DefaultMembershipTypeId
                };
                await _customers.AddAsync(customer);
                await _rentalUow.SaveChangesAsync();
            }

            user.CustomerId = customer.Id;
            var update = await _users.UpdateAsync(user);
            if (!update.Succeeded)
            {
                _logger.LogError("Link user {UserId} -> customer {CustomerId} failed: {Errors}",
                    user.Id, customer.Id, string.Join(", ", update.Errors.Select(e => e.Description)));
                return null;
            }
            return customer.Id;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "EnsureCustomerAsync failed for user {UserId}", user.Id);
            return null;   // the user keeps working; CustomerId stays null until the next attempt
        }
    }
}