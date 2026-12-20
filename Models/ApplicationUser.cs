using Microsoft.AspNetCore.Identity;

namespace TP2.Models;

public class ApplicationUser : IdentityUser
{
    [PersonalData]
    public string City { get; set; } = "";

    public int? CustomerId { get; set; }
}