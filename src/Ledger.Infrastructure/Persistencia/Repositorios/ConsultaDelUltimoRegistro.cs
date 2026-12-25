using Ledger.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

public sealed class ConsultaDelUltimoRegistro(IDbContextFactory<LedgerDbContext> fabrica) : IConsultaDelUltimoRegistro
{
    // Se ordena por rowid, que sigue el orden en que se guardó: una sola venta anotada con la fecha adelantada tendría la
    // fecha mayor durante años.
    public async Task<DateTime?> LeerAsync(CancellationToken cancellationToken = default)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Database.SqlQuery<DateTime?>(
            $"""
            SELECT MAX(Momento) AS Value FROM (
                SELECT * FROM (SELECT Fecha AS Momento FROM MovimientoInventario ORDER BY rowid DESC LIMIT 1)
                UNION ALL SELECT * FROM (SELECT Registrado FROM Pago ORDER BY rowid DESC LIMIT 1)
                UNION ALL SELECT * FROM (SELECT Registrado FROM Gasto ORDER BY rowid DESC LIMIT 1)
                UNION ALL SELECT * FROM (SELECT Abierta FROM CajaDiaria ORDER BY rowid DESC LIMIT 1))
            """).SingleAsync(cancellationToken);
    }
}
