using Krosoft.Extensions.Data.EntityFramework.InMemory.Extensions;
using Krosoft.Extensions.Testing.Data.EntityFramework.Extensions;
using Krosoft.Extensions.Testing.Data.EntityFramework.Tests.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Krosoft.Extensions.Testing.Data.EntityFramework.Tests.Extensions;

[TestClass]
public class ServiceProviderExtensionsTests : BaseTest
{
    private ServiceProvider _serviceProvider = null!;

    protected override void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContextInMemory<TacheContext>(true);
    }

    [TestInitialize]
    public void SetUp()
    {
        _serviceProvider = CreateServiceCollection();
    }

    [TestCleanup]
    public async Task Cleanup() => await _serviceProvider.DisposeAsync();

    [TestMethod]
    public async Task SeedAsync_EntitesAjoutees_SontSauvegardees()
    {
        await _serviceProvider.SeedAsync<TacheContext>(db => db.Taches.Add(new Tache { Id = 1, Libelle = "Visite" }));

        using var scope = _serviceProvider.CreateScope();
        var taches = await scope.ServiceProvider.GetRequiredService<TacheContext>().Taches.ToListAsync();

        Check.That(taches.Select(t => t.Libelle)).ContainsExactly("Visite");
    }

    [TestMethod]
    public async Task SeedAsync_SeedAsynchrone_EstSauvegardeAvantLaLiberationDuScope()
    {
        await _serviceProvider.SeedAsync<TacheContext>(async db => await db.Taches.AddAsync(new Tache { Id = 1, Libelle = "Appel" }));

        using var scope = _serviceProvider.CreateScope();

        Check.That(await scope.ServiceProvider.GetRequiredService<TacheContext>().Taches.CountAsync()).IsEqualTo(1);
    }

    [TestMethod]
    public async Task SeedAsync_PuisAttachDUnStubDeMemeCle_NeLevePasDeConflitDeSuivi()
    {
        await _serviceProvider.SeedAsync<TacheContext>(db => db.Taches.Add(new Tache { Id = 1, Libelle = "Visite" }));

        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TacheContext>();
        var stub = new Tache { Id = 1, Libelle = "Rendez-vous" };
        db.Taches.Attach(stub);
        db.Entry(stub).Property(t => t.Libelle).IsModified = true;
        await db.SaveChangesAsync();

        db.ChangeTracker.Clear();
        Check.That((await db.Taches.SingleAsync()).Libelle).IsEqualTo("Rendez-vous");
    }
}
