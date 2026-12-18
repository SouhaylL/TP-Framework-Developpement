using Microsoft.AspNetCore.Mvc.Rendering;

namespace TP2.Models;

public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = null!;                    // SQL (catalogue)
    public List<SelectListItem> Customers { get; set; } = new(); // SQL (location)
    public List<Review> Reviews { get; set; } = new();           // MongoDB
    public double? AverageRating { get; set; }                   // MongoDB
    public int ReviewCount { get; set; }
}