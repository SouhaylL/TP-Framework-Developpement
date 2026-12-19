using Microsoft.EntityFrameworkCore;
using TP2.Models;
using TP2.Repositories;

namespace TP2.Services;

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre> _genres;
    private readonly IMovieRepository _movies;

    public GenreService(IGenericRepository<Genre> genres, IMovieRepository movies)
    {
        _genres = genres;
        _movies = movies;
    }

    // 8. Vrai uniquement si le genre existe et ne contient aucun film
    public async Task<bool> CanDeleteGenreAsync(Guid genreId)
    {
        if (!await _genres.Query().AnyAsync(g => g.Id == genreId))
            return false;

        // All : tous les films existants appartiennent à un autre genre.
        // Équivalent : !await _movies.Query().AnyAsync(m => m.GenreId == genreId)
        return await _movies.Query().AllAsync(m => m.GenreId != genreId);
    }
}