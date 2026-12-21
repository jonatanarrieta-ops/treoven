using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Ledger.Infrastructure.Persistencia;

// Solo la usa dotnet ef para generar migraciones.
public sealed class FabricaDeDisenio : IDesignTimeDbContextFactory<LedgerDbContext>
{
    public LedgerDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<LedgerDbContext>()
            .UseSqlite(ConexionSqlite.CadenaPara("ledger-disenio.db"))
            .Options);
}
