using Microsoft.EntityFrameworkCore;
using TP2.Data;
using TP2.Models;
using TP2.Services;
using TP2.Repositories;
using MongoDB.Driver;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseMySql(connectionString, Microsoft.EntityFrameworkCore.ServerVersion.AutoDetect(connectionString)));
var rentalConnection = builder.Configuration.GetConnectionString("DefaultConnection2");
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseMySql(rentalConnection, Microsoft.EntityFrameworkCore.ServerVersion.AutoDetect(rentalConnection)));
var mongoClient = new MongoClient(builder.Configuration["MongoDb:ConnectionString"]);
builder.Services.AddSingleton<IMongoClient>(mongoClient);
builder.Services.AddSingleton<ReviewService>();
builder.Services.AddSingleton(mongoClient.GetDatabase(builder.Configuration["MongoDb:DatabaseName"]));
builder.Services.AddScoped<RentalService>();
builder.Services
    .AddRepository<Movie, CatalogDbContext>()
    .AddRepository<Genre, CatalogDbContext>()
    .AddRepository<Customer, RentalDbContext>()
    .AddRepository<Rental, RentalDbContext>()
    .AddRepository<MembershipType, RentalDbContext>();
builder.Services.AddScoped<ICatalogUnitOfWork, CatalogUnitOfWork>();
builder.Services.AddScoped<IRentalUnitOfWork, RentalUnitOfWork>();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    var movies = await sp.GetRequiredService<IGenericRepository<Movie>>().GetAllAsync();
    var customers = await sp.GetRequiredService<IGenericRepository<Customer>>().GetAllAsync();
    Console.WriteLine($"Films : {movies.Count}, Clients : {customers.Count}");
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

