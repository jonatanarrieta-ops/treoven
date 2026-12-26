using Treoven.Application.Caja;
using Treoven.Domain.Caja;
using Microsoft.EntityFrameworkCore;

namespace Treoven.Infrastructure.Persistencia.Repositorios;

public sealed class CajaRepository(IDbContextFactory<TreovenDbContext> fabrica) : ICajaRepository
{
    public async Task<CajaDiaria?> ObtenerAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await Cajas(contexto).SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<CajaDiaria?> DelDiaAsync(DateOnly dia, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await Cajas(contexto).SingleOrDefaultAsync(c => c.Dia == dia, cancellationToken);
    }

    public async Task<CajaDiaria?> SinCerrarAntesDeAsync(DateOnly dia, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await Cajas(contexto)
            .Where(c => c.Dia < dia && c.Cerrada == null)
            .OrderBy(c => c.Dia)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CajaDiaria?> UltimaHastaAsync(DateOnly dia, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await Cajas(contexto)
            .Where(c => c.Dia <= dia)
            .OrderByDescending(c => c.Dia)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<DateOnly?> PrimerDiaAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.CajasDiarias.MinAsync(c => (DateOnly?)c.Dia, cancellationToken);
    }

    public async Task<IReadOnlyList<CajaDiaria>> ListarAsync(
        DateOnly? desde, DateOnly? hasta, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await Cajas(contexto)
            .Where(c => (desde == null || c.Dia >= desde) && (hasta == null || c.Dia <= hasta))
            .OrderByDescending(c => c.Dia)
            .ToListAsync(cancellationToken);
    }

    public async Task AgregarAsync(CajaDiaria caja, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.CajasDiarias.Add(caja);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    // Se copia sobre la guardada porque con Update EF no borra la cuenta del cierre al volver a abrir la caja.
    public async Task ActualizarAsync(CajaDiaria caja, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var guardada = await contexto.CajasDiarias
            .Include(c => c.Movimientos)
            .SingleAsync(c => c.Id == caja.Id, cancellationToken);

        contexto.Entry(guardada).CurrentValues.SetValues(caja);
        contexto.Entry(guardada).Reference(c => c.Cierre).CurrentValue = caja.Cierre;

        contexto.AddRange(caja.Movimientos.ExceptBy(guardada.Movimientos.Select(m => m.Id), m => m.Id).ToList());
        await contexto.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<CajaDiaria> Cajas(TreovenDbContext contexto) =>
        contexto.CajasDiarias.AsNoTracking().Include(c => c.Movimientos.OrderBy(m => m.Id));
}
