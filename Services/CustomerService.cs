using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TP2.Models;
using TP2.Repositories;
using TP2.ViewModels;

namespace TP2.Services;

public interface ICustomerService
{
    Task<IReadOnlyList<Customer>> GetCustomersWithMembershipAsync();          // Include
    Task<IReadOnlyList<CustomerListItemViewModel>> GetCustomerListAsync();    // Select
    Task<List<SelectListItem>> GetMembershipOptionsAsync();
    Task CreateAsync(Customer customer);
}

public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer> _customers;
    private readonly IGenericRepository<MembershipType> _memberships;
    private readonly IRentalUnitOfWork _uow;

    public CustomerService(IGenericRepository<Customer> customers,
        IGenericRepository<MembershipType> memberships, IRentalUnitOfWork uow)
    {
        _customers = customers;
        _memberships = memberships;
        _uow = uow;
    }

    public async Task<IReadOnlyList<Customer>> GetCustomersWithMembershipAsync()
    {
        var query = _customers.Query().Include(c => c.MembershipType).OrderBy(c => c.Name);
        Console.WriteLine("--- SQL Include ---\n" + query.ToQueryString());
        return await query.ToListAsync();
    }

    public async Task<IReadOnlyList<CustomerListItemViewModel>> GetCustomerListAsync()
    {
        var query = _customers.Query()
            .OrderBy(c => c.Name)
            .Select(c => new CustomerListItemViewModel
            {
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType!.Name,
                DiscountPercent = c.MembershipType!.DiscountPercent
            });
        Console.WriteLine("--- SQL Select ---\n" + query.ToQueryString());
        return await query.ToListAsync();
    }

    public async Task<List<SelectListItem>> GetMembershipOptionsAsync() =>
        await _memberships.Query()
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToListAsync();

    public async Task CreateAsync(Customer customer)
    {
        await _customers.AddAsync(customer);
        await _uow.SaveChangesAsync();
    }
}