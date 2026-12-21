using Ledger.Application.Gastos;
using Ledger.Application.Productos;
using Ledger.Domain.Common;
using Ledger.Domain.Compras;
using Ledger.Domain.Gastos;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

public sealed class GastoRepository(IDbContextFactory<LedgerDbContext> fabrica) : IGastoRepository
{
    public async Task<ResultadoDeGastos> BuscarAsync(FiltroGastos filtro, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);

        var gastos = contexto.Gastos.AsNoTracking();
        if (filtro.Desde is DateOnly desde)
        {
            gastos = gastos.Where(g => g.Fecha >= desde);
        }

        if (filtro.Hasta is DateOnly hasta)
        {
            gastos = gastos.Where(g => g.Fecha <= hasta);
        }

        var filas = await gastos
            .OrderByDescending(g => g.Fecha)
            .ThenByDescending(g => g.Id)
            .Select(g => new
            {
                g.Id,
                g.Tipo,
                g.Concepto,
                g.Fecha,
                g.Valor,
                g.Nota,
                Proveedor = g.Proveedor == null ? null : g.Proveedor.Nombre,
                Contacto = g.Proveedor == null ? null : g.Proveedor.Contacto,
            })
            .ToListAsync(cancellationToken);

        // El texto se compara sin tildes; con los pocos gastos de un periodo es más simple filtrarlo aquí.
        string texto = TextoDeBusqueda.Normalizar(filtro.Texto);
        var lista = filas
            .Where(f => texto.Length == 0
                || TextoDeBusqueda.Normalizar(f.Concepto).Contains(texto, StringComparison.Ordinal)
                || TextoDeBusqueda.Normalizar(f.Proveedor).Contains(texto, StringComparison.Ordinal))
            .Select(f => new GastoResumen(f.Id, f.Tipo, f.Concepto, f.Fecha, f.Valor.Valor, f.Proveedor, f.Contacto, f.Nota))
            .ToList();

        // Los totales son del periodo y el texto; el tipo solo filtra la lista.
        var mostrados = filtro.Tipo is TipoGasto tipo ? [.. lista.Where(g => g.Tipo == tipo)] : lista;
        return new ResultadoDeGastos(
            mostrados,
            lista.Where(g => g.Tipo == TipoGasto.Fijo).Sum(g => g.Valor),
            lista.Where(g => g.Tipo == TipoGasto.Variable).Sum(g => g.Valor));
    }

    public async Task<IReadOnlyList<string>> ListarConceptosAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var conceptos = await contexto.Gastos.AsNoTracking().Select(g => g.Concepto).Distinct().ToListAsync(cancellationToken);
        return [.. conceptos.Order(StringComparer.CurrentCultureIgnoreCase)];
    }

    public async Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Proveedores.AsNoTracking()
            .OrderBy(p => p.NombreBusqueda)
            .Select(p => new OpcionDeLista(p.Id, p.Nombre))
            .ToListAsync(cancellationToken);
    }

    public async Task<Proveedor?> BuscarProveedorAsync(string nombreBusqueda, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Proveedores.AsNoTracking()
            .SingleOrDefaultAsync(p => p.NombreBusqueda == nombreBusqueda, cancellationToken);
    }

    public async Task<Gasto?> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Gastos.AsNoTracking()
            .Include(g => g.Proveedor)
            .SingleOrDefaultAsync(g => g.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Gasto>> ListarFijosAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Gastos.AsNoTracking()
            .Where(g => g.Tipo == TipoGasto.Fijo && g.Fecha >= desde && g.Fecha <= hasta)
            .OrderBy(g => g.Fecha)
            .ToListAsync(cancellationToken);
    }

    public async Task AgregarAsync(IReadOnlyCollection<Gasto> gastos, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gastos);
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        foreach (var gasto in gastos)
        {
            MarcarProveedor(contexto, gasto);
            contexto.Gastos.Add(gasto);
        }

        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task ActualizarAsync(Gasto gasto, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        MarcarProveedor(contexto, gasto);
        contexto.Gastos.Update(gasto);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    public async Task EliminarAsync(Gasto gasto, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        contexto.Gastos.Remove(gasto);
        await contexto.SaveChangesAsync(cancellationToken);
    }

    // El proveedor nuevo se inserta; uno existente solo se actualiza (por ejemplo, si cambió su contacto).
    private static void MarcarProveedor(LedgerDbContext contexto, Gasto gasto)
    {
        if (gasto.Proveedor is not { } proveedor)
        {
            return;
        }

        if (proveedor.Id == 0)
        {
            contexto.Proveedores.Add(proveedor);
        }
        else
        {
            contexto.Proveedores.Update(proveedor);
        }
    }
}
