using Microsoft.EntityFrameworkCore;

namespace Krosoft.Extensions.Testing.Data.EntityFramework.Tests.Core;

public class TacheContext(DbContextOptions<TacheContext> options) : DbContext(options)
{
    public DbSet<Tache> Taches => Set<Tache>();
}
