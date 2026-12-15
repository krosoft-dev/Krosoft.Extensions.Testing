using Krosoft.Extensions.Data.EntityFramework.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Krosoft.Extensions.Testing.Data.EntityFramework.Extensions;

public static class ServiceProviderExtensions
{
    /// <summary>
    /// Recrée la base (supprimée puis recréée) et rejoue le seed enregistré via <c>AddSeedService</c>.
    /// Destiné à remettre une base InMemory à zéro entre deux tests partageant le même hôte.
    /// </summary>
    public static void ResetDatabase<TDbContext>(this IServiceProvider services) where TDbContext : DbContext
    {
        using var scope = services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<TDbContext>();
        db.Database.EnsureDeleted();
        db.Database.EnsureCreated();

        // Le seed service est scoped : l'instance du scope n'a jamais été initialisée.
        var seedService = scope.ServiceProvider.GetRequiredService<ISeedService<TDbContext>>();
        seedService.InitializeDbForTests(db);
    }

    /// <summary>
    /// Alimente la base dans un scope dédié, sauvegarde puis libère le contexte : le code testé démarre ensuite
    /// avec un contexte vide, comme une vraie requête, sans entité déjà suivie.
    /// </summary>
    public static async Task SeedAsync<TDbContext>(this IServiceProvider services,
                                                   Func<TDbContext, Task> seed,
                                                   CancellationToken cancellationToken = default) where TDbContext : DbContext
    {
        await using var scope = services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<TDbContext>();
        await seed(db);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Alimente la base dans un scope dédié, sauvegarde puis libère le contexte.
    /// </summary>
    public static Task SeedAsync<TDbContext>(this IServiceProvider services,
                                             Action<TDbContext> seed,
                                             CancellationToken cancellationToken = default) where TDbContext : DbContext
        => services.SeedAsync<TDbContext>(db =>
        {
            seed(db);
            return Task.CompletedTask;
        }, cancellationToken);
}
