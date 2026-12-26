using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Treoven.Infrastructure.Persistencia;

// Solo la usa dotnet ef para generar migraciones.
public sealed class FabricaDeDisenio : IDesignTimeDbContextFactory<TreovenDbContext>
{
    public TreovenDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<TreovenDbContext>()
            .UseSqlite(ConexionSqlite.CadenaPara("ivranoq-disenio.db"))
            .Options);
}
