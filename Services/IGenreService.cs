using Microsoft.EntityFrameworkCore;
using TP2.Models;
using TP2.Repositories;

namespace TP2.Services;

public interface IGenreService
{
    Task<bool> CanDeleteGenreAsync(Guid genreId);
}