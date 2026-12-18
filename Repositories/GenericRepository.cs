using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace TP2.Repositories;

public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly DbContext _context;
    protected readonly DbSet<T> _set;

    public GenericRepository(DbContext context)
    {
        _context = context;
        _set = context.Set<T>();
    }

    public async Task<IReadOnlyList<T>> GetAllAsync() =>
        await _set.AsNoTracking().ToListAsync();

    public async Task<T?> GetByIdAsync(object id) =>
        await _set.FindAsync(id);

    public async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate) =>
        await _set.AsNoTracking().Where(predicate).ToListAsync();

    public async Task AddAsync(T entity) => await _set.AddAsync(entity);
    public void Update(T entity) => _set.Update(entity);
    public void Remove(T entity) => _set.Remove(entity);

    public IQueryable<T> Query() => _set.AsNoTracking();
}