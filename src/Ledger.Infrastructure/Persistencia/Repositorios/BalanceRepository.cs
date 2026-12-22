using Ledger.Application.Balance;
using Ledger.Domain.Balance;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

public sealed class BalanceRepository(IDbContextFactory<LedgerDbContext> fabrica) : IBalanceRepository
{
    public async Task<IReadOnlyList<BalanceResumen>> ListarAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var balances = await contexto.BalancesGuardados.AsNoTracking()
            .OrderByDescending(b => b.Desde)
            .ThenByDescending(b => b.Hasta)
            .ToListAsync(cancellationToken);
        return [.. balances.Select(Resumir)];
    }

    public async Task<bool> ExisteAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.BalancesGuardados.AnyAsync(b => b.Desde == desde && b.Hasta == hasta, cancellationToken);
    }

    public async Task AgregarAsync(BalanceGuardado balance, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.BalancesGuardados.Add(balance);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> EliminarAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.BalancesGuardados.Where(b => b.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
    }

    private static BalanceResumen Resumir(BalanceGuardado balance)
    {
        var enPesos = balance.Indicadores.EnPesos();
        return new BalanceResumen(
            balance.Id, balance.Desde, balance.Hasta, balance.FechaGuardado, enPesos.VentasBrutas.Valor, enPesos.UtilidadNeta.Valor);
    }
}
