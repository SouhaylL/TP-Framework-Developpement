using Microsoft.AspNetCore.Mvc;
using AspCoreFirstApp.Models; 

namespace AspCoreFirstApp.Controllers
{
    public class MovieController : Controller
    {
        // GET: /Movie/Index ou simplement /Movie
        private static readonly List<Movie> movies = new()
        {
            new Movie { Id = 1, Name = "Inception",         Image = "/images/inception.jpg" },
            new Movie { Id = 2, Name = "The Matrix",        Image = "/images/matrix.jpg" },
            new Movie { Id = 3, Name = "Interstellar",      Image = "/images/interstellar.jpg" },
            new Movie { Id = 4, Name = "Blade Runner 2049", Image = "/images/bladerunner.jpg" }
        };

        [Route("Movie")]
        [Route("Movie/Index")]
        public IActionResult Index()
        {
            return View(movies);
        }

        // GET: /Movie/Edit/1
        [Route("Movie/Edit/{id:int}")]
        public IActionResult Edit(int id)
        {
            return Content("Test Id = " + id);
        }
        [Route("Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}")]
        public IActionResult ByRelease(int year,int? month)
        {
            return Content($"Year: {year}, Month: {month?.ToString() ?? "N/A"}");
        }
        [Route("Movie/Details/{id:int}")]
        public IActionResult Details(int id)
        {
            var data = new List<MovieCustomerViewModel>
            {
                new MovieCustomerViewModel
                {
                    Movie = new Movie { Id = 1, Name = "Inception" },
                    Customers = new List<Customer>
                    {
                        new Customer { Id = 1, Name = "John Doe" },
                        new Customer { Id = 2, Name = "Jane Smith" }
                    }
                },
                new MovieCustomerViewModel
                {
                    Movie = new Movie { Id = 2, Name = "The Matrix" },
                    Customers = new List<Customer>
                    {
                        new Customer { Id = 3, Name = "Alice Johnson" },
                        new Customer { Id = 4, Name = "Bob Brown" }
                    }
                }
            };

            var vm = data.FirstOrDefault(v => v.Movie.Id == id);
            if (vm == null) return NotFound();

            return View(vm);
        }
        [Route("Movie/Info/{id:int}")]
        public IActionResult MovieDetails(int id)   
        {
            var movie = movies.FirstOrDefault(m => m.Id == id);
            if (movie == null) return NotFound();
            return View(movie);
        }
        [Route("Customer/{id:int}")]
        public IActionResult CustomerDetails(int id)
        {
            var data = new List<Customer> 
            {
                new Customer { Id = 1, Name = "John Doe" },
                new Customer { Id = 2, Name = "Jane Smith" },
                new Customer { Id = 3, Name = "Alice Johnson" },
                new Customer { Id = 4, Name = "Bob Brown" }
            };
            var customer = data.FirstOrDefault(c => c.Id == id);
            if (customer == null) return Content("Customer not found");
            return Content("Name: " + customer.Name);
        }
        
    }
}