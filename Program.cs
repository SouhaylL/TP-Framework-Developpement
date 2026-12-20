using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using MongoDB.Driver;
using TP2.Data;
using TP2.Models;
using TP2.Repositories;
using TP2.Services;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// Bases relationnelles : un contexte par domaine
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseMySql(connectionString,
        Microsoft.EntityFrameworkCore.ServerVersion.AutoDetect(connectionString)));

var rentalConnection = builder.Configuration.GetConnectionString("DefaultConnection2");
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseMySql(rentalConnection,
        Microsoft.EntityFrameworkCore.ServerVersion.AutoDetect(rentalConnection)));

// MongoDB (avis clients)
var mongoClient = new MongoClient(builder.Configuration["MongoDb:ConnectionString"]);
builder.Services.AddSingleton<IMongoClient>(mongoClient);
builder.Services.AddSingleton(mongoClient.GetDatabase(builder.Configuration["MongoDb:DatabaseName"]));

// Repositories : une entrée par entité, avec son contexte
builder.Services
    .AddRepository<Genre, CatalogDbContext>()
    .AddRepository<Customer, RentalDbContext>()
    .AddRepository<Rental, RentalDbContext>()
    .AddRepository<MembershipType, RentalDbContext>();
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<IGenericRepository<Movie>>(sp => sp.GetRequiredService<IMovieRepository>());
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();

// Unit of Work : un par contexte
builder.Services.AddScoped<ICatalogUnitOfWork, CatalogUnitOfWork>();
builder.Services.AddScoped<IRentalUnitOfWork, RentalUnitOfWork>();

// Services : scoped, car ils dépendent de repositories scoped (voir Q5)
builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<IGenreService, GenreService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IRentalService, RentalService>();
builder.Services.AddScoped<IUserCustomerService, UserCustomerService>();

var identityConnection = builder.Configuration.GetConnectionString("IdentityConnection");
builder.Services.AddDbContext<AppIdentityDbContext>(options =>
    options.UseMySql(identityConnection,
        Microsoft.EntityFrameworkCore.ServerVersion.AutoDetect(identityConnection)));

builder.Services.AddDefaultIdentity<ApplicationUser>(o => o.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppIdentityDbContext>();

builder.Services.Configure<IdentityOptions>(o =>
{
    o.Password.RequiredLength = 8;
    o.Password.RequireDigit = true;
    o.Password.RequireUppercase = true;
    o.Password.RequireLowercase = true;
    o.Password.RequireNonAlphanumeric = false;
});

builder.Services.AddRazorPages();

var app = builder.Build();
await IdentitySeeder.SeedAsync(app.Services);

// Pipeline HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();   
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages().WithStaticAssets();

app.Run();