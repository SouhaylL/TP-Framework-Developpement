using Microsoft.EntityFrameworkCore;
using TP2.Models;
using TP2.Repositories;

namespace TP2.Services;

public interface IGenreService
{
    Task<IReadOnlyList<Genre>> GetAllAsync();
    Task CreateAsync(Genre genre);
    Task<bool> CanDeleteGenreAsync(Guid genreId);
}

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre> _genres;
    private readonly IMovieRepository _movies;
    private readonly ICatalogUnitOfWork _uow;

    public GenreService(IGenericRepository<Genre> genres, IMovieRepository movies, ICatalogUnitOfWork uow)
    {
        _genres = genres;
        _movies = movies;
        _uow = uow;
    }

    public async Task<IReadOnlyList<Genre>> GetAllAsync() =>
        await _genres.Query().OrderBy(g => g.Name).ToListAsync();

    public async Task CreateAsync(Genre genre)
    {
        await _genres.AddAsync(genre);
        await _uow.SaveChangesAsync();
    }

    public async Task<bool> CanDeleteGenreAsync(Guid genreId)
    {
        if (!await _genres.Query().AnyAsync(g => g.Id == genreId))
            return false;
        return await _movies.Query().AllAsync(m => m.GenreId != genreId);
    }
}