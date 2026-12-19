using Microsoft.EntityFrameworkCore;
using TP2.Models;
using TP2.Repositories;
using TP2.ViewModels;

namespace TP2.Services;

public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Genre> _genres;

    public MovieService(IMovieRepository movies, IGenericRepository<Genre> genres)
    {
        _movies = movies;
        _genres = genres;
    }

    public async Task<IReadOnlyList<Movie>> GetMoviesByGenreNameAsync(string genreName) =>
        await _movies.Query()
            .Include(m => m.Genre)
            .Where(m => m.Genre!.Name == genreName)
            .OrderBy(m => m.Name)
            .ToListAsync();

    public async Task<IReadOnlyList<Movie>> GetAllOrderedAsync() =>
        await _movies.Query()
            .Include(m => m.Genre)
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .ToListAsync();

    public Task<IReadOnlyList<Movie>> GetByGenreIdAsync(Guid genreId) =>
        _movies.GetByGenreAsync(genreId);

    public async Task<PagedResult<Movie>> GetAvailableByGenrePagedAsync(
        Guid genreId, string? sortOrder, int page, int pageSize)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 5;

        IQueryable<Movie> filtered = _movies.Query()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable && m.GenreId == genreId);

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

        return new PagedResult<Movie> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
    }

    // 5. Projection : la requête SQL ne sélectionne que 3 colonnes, l'entité n'est jamais exposée
    public async Task<IReadOnlyList<MovieListItemVm>> GetMovieListAsync() =>
        await _movies.Query()
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm
            {
                Name = m.Name ?? "",
                GenreName = m.Genre!.Name ?? "",
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();

    // 6. Nombre de films par genre, y compris les genres sans film
    public async Task<IReadOnlyList<GenreMovieCountVm>> GetMovieCountByGenreAsync()
    {
        // GroupBy exécuté par MySQL : il ne produit un groupe que pour les genres ayant au moins un film
        var counts = await _movies.Query()
            .GroupBy(m => m.GenreId)
            .Select(g => new { GenreId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GenreId, x => x.Count);

        // On repart donc de la table des genres pour ne perdre aucun genre vide
        var genres = await _genres.Query().ToListAsync();

        return genres
            .Select(g => new GenreMovieCountVm
            {
                GenreId = g.Id,
                GenreName = g.Name ?? "",
                MovieCount = counts.GetValueOrDefault(g.Id)   // 0 si absent
            })
            .OrderByDescending(x => x.MovieCount)
            .ThenBy(x => x.GenreName)
            .ToList();
    }

    // 7. Filtres optionnels composés dynamiquement sur un IQueryable
    public async Task<IReadOnlyList<MovieListItemVm>> SearchAsync(
        string? keyword, Guid? genreId, bool onlyAvailable)
    {
        IQueryable<Movie> query = _movies.Query();   // rien n'est envoyé à la base

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLower();
            query = query.Where(m => m.Name!.ToLower().Contains(kw));   // insensible à la casse
        }

        if (genreId.HasValue)
            query = query.Where(m => m.GenreId == genreId.Value);

        if (onlyAvailable)
            query = query.Where(m => m.IsAvailable);

        // Un seul SQL, avec uniquement les clauses WHERE réellement ajoutées
        return await query
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm
            {
                Name = m.Name ?? "",
                GenreName = m.Genre!.Name ?? "",
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();
    }
}