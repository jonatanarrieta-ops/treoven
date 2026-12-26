using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Ivranoq.Infrastructure.Persistencia;

// Solo la usa dotnet ef para generar migraciones.
public sealed class FabricaDeDisenio : IDesignTimeDbContextFactory<IvranoqDbContext>
{
    public IvranoqDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<IvranoqDbContext>()
            .UseSqlite(ConexionSqlite.CadenaPara("ivranoq-disenio.db"))
            .Options);
}
