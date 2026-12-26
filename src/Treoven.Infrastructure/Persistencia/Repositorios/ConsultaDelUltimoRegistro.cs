using Treoven.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Treoven.Infrastructure.Persistencia.Repositorios;

public sealed class ConsultaDelUltimoRegistro(IDbContextFactory<TreovenDbContext> fabrica) : IConsultaDelUltimoRegistro
{
    // Una fecha adelantada no debe hacer dudar durante años. Por eso se ordena por rowid, que sigue el orden en que se guardó,
    // y no se miran los gastos ni la caja: puede pasar mucho tiempo sin anotar otro que tape al equivocado.
    public async Task<DateTime?> LeerAsync(CancellationToken cancellationToken = default)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Database.SqlQuery<DateTime?>(
            $"""
            SELECT MAX(Momento) AS Value FROM (
                SELECT * FROM (SELECT Fecha AS Momento FROM MovimientoInventario ORDER BY rowid DESC LIMIT 1)
                UNION ALL SELECT * FROM (SELECT Registrado FROM Pago ORDER BY rowid DESC LIMIT 1))
            """).SingleAsync(cancellationToken);
    }
}
