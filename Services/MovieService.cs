using Microsoft.EntityFrameworkCore;
using TP2.Models;
using TP2.Repositories;
using TP2.ViewModels;

namespace TP2.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;

    public MovieService(IMovieRepository movies) => _movies = movies;

    // 1. Films du genre choisi par l'utilisateur (par son nom)
    public async Task<IReadOnlyList<Movie>> GetMoviesByGenreNameAsync(string genreName) =>
        await _movies.Query()
            .Include(m => m.Genre)
            .Where(m => m.Genre!.Name == genreName)
            .OrderBy(m => m.Name)
            .ToListAsync();

    // 2. Tous les films : nom croissant, puis genre
    public async Task<IReadOnlyList<Movie>> GetAllOrderedAsync() =>
        await _movies.Query()
            .Include(m => m.Genre)
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .ToListAsync();

    // 3. Films par GenreId : simple accès aux données, donc délégué au repository
    public Task<IReadOnlyList<Movie>> GetByGenreIdAsync(Guid genreId) =>
        _movies.GetByGenreAsync(genreId);

    // 4. Films disponibles d'un genre, avec tri et pagination
    public async Task<PagedResult<Movie>> GetAvailableByGenrePagedAsync(
        Guid genreId, string? sortOrder, int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 5;

        IQueryable<Movie> filtered = _movies.Query()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable && m.GenreId == genreId);

        // ThenBy(Id) rend l'ordre déterministe : sans lui, deux films de même nom
        // pourraient changer de page d'une requête à l'autre.
        IOrderedQueryable<Movie> ordered = sortOrder switch
        {
            "name_desc" => filtered.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
            "id"        => filtered.OrderBy(m => m.Id),
            "id_desc"   => filtered.OrderByDescending(m => m.Id),
            _           => filtered.OrderBy(m => m.Name).ThenBy(m => m.Id)
        };

        var paged = ordered.Skip((page - 1) * pageSize).Take(pageSize);

        var total = await filtered.CountAsync();
        var items = await paged.ToListAsync();

        return new PagedResult<Movie>
        {
            Items = items, Page = page, PageSize = pageSize, TotalCount = total
        };
    }
}