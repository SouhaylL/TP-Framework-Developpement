using Microsoft.EntityFrameworkCore;

namespace TP2.Repositories;

public static class RepositoryRegistration
{
    public static IServiceCollection AddRepository<TEntity, TContext>(this IServiceCollection services)
        where TEntity : class
        where TContext : DbContext
        => services.AddScoped<IGenericRepository<TEntity>>(sp =>
            new GenericRepository<TEntity>(sp.GetRequiredService<TContext>()));
}