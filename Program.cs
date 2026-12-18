using Microsoft.EntityFrameworkCore;
using TP2.Models;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Catalogue (Movie, Genre)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ApplicationdbContext>(options =>
    options.UseMySql(connectionString, Microsoft.EntityFrameworkCore.ServerVersion.AutoDetect(connectionString)));

// Location (Customer, Rental) : deuxième base de données
var rentalConnection = builder.Configuration.GetConnectionString("DefaultConnection2");
builder.Services.AddDbContext<RentalDbContext>(options =>
    options.UseMySql(rentalConnection, Microsoft.EntityFrameworkCore.ServerVersion.AutoDetect(rentalConnection)));

// MongoDB (avis clients)
var mongoClient = new MongoClient(builder.Configuration["MongoDb:ConnectionString"]);
builder.Services.AddSingleton<IMongoClient>(mongoClient);
builder.Services.AddSingleton(mongoClient.GetDatabase(builder.Configuration["MongoDb:DatabaseName"]));

var app = builder.Build();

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