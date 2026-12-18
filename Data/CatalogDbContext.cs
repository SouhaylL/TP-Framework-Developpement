using Microsoft.EntityFrameworkCore;
using TP2.Models;
using System.Text.Json;

namespace TP2.Data;

public class CatalogDbContext : DbContext
{
    public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options) { }

    public DbSet<Movie>? movies { get; set; }
    public DbSet<Genre> genres { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Genre (1) -> Movie (N)
        modelBuilder.Entity<Movie>()
            .HasOne(m => m.Genre)
            .WithMany(g => g.Movies)
            .HasForeignKey(m => m.GenreId);

        // SEED: genres from the JSON file
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
        var genreList = JsonSerializer.Deserialize<List<Genre>>(
                            File.ReadAllText(path),
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                        ?? new List<Genre>();

        modelBuilder.Entity<Genre>().HasData(genreList);

        // SEED: movies (foreign keys only, no navigation properties)
        var action = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285");
        var scienceFiction = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");

        modelBuilder.Entity<Movie>().HasData(
            new Movie { Id = 1, Name = "Inception",    GenreId = scienceFiction, IsAvailable = true },
            new Movie { Id = 2, Name = "Gladiator",    GenreId = action,         IsAvailable = true },
            new Movie { Id = 3, Name = "Interstellar", GenreId = scienceFiction, IsAvailable = true });
    }
}