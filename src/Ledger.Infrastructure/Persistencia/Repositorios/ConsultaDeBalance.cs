using Ledger.Application.Balance;
using Ledger.Domain.Balance;
using Ledger.Domain.Common;
using Ledger.Domain.Gastos;
using Ledger.Domain.Ventas;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

// Suma lo de un periodo para el balance (RF-BAL-02 y 03). Las ventas, compras y abonos anulados no cuentan.
public sealed class ConsultaDeBalance(IDbContextFactory<LedgerDbContext> fabrica) : IConsultaDeBalance
{
    private const string SinCategoria = "Sin categoría";

    public async Task<IndicadoresDeBalance> CalcularIndicadoresAsync(
        DateOnly desde, DateOnly hasta, CancellationToken cancellationToken) =>
        (await CalcularAsync(desde, hasta, cancellationToken)).Indicadores;

    public async Task<DatosDelPeriodo> CalcularAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var inicio = desde.ToDateTime(TimeOnly.MinValue);
        var fin = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var ventas = await contexto.Ventas.AsNoTracking()
            .Where(v => !v.Anulada && v.Fecha >= inicio && v.Fecha < fin)
            .Select(v => new
            {
                v.Fecha,
                v.CanalVentaId,
                v.TotalBruto,
                v.Comision,
                Lineas = v.Lineas.Select(l => new { l.PresentacionId, l.Cantidad, l.PrecioUnitario, l.CostoUnitario }).ToList(),
            })
            .ToListAsync(cancellationToken);
        var lineas = ventas.SelectMany(v => v.Lineas).ToList();

        var gastos = await contexto.Gastos.AsNoTracking()
            .Where(g => g.Fecha >= desde && g.Fecha <= hasta)
            .Select(g => new { g.Tipo, g.Valor })
            .ToListAsync(cancellationToken);

        var compras = await contexto.Compras.AsNoTracking()
            .Where(c => !c.Anulada && c.Fecha >= desde && c.Fecha <= hasta)
            .Select(c => new { c.CargosAdicionales, Lineas = c.Lineas.Select(l => new { l.Cantidad, l.CostoUnitario }).ToList() })
            .ToListAsync(cancellationToken);

        var pagos = await contexto.Ventas.AsNoTracking()
            .Where(v => !v.Anulada)
            .SelectMany(v => v.Pagos)
            .Where(p => !p.Anulado && p.Fecha >= inicio && p.Fecha < fin)
            .Select(p => new { p.MetodoPagoId, p.Monto })
            .ToListAsync(cancellationToken);

        var saldos = await SaldosAlCierreAsync(contexto, fin, cancellationToken);
        var inventario = await InventarioAlCierreAsync(contexto, fin, cancellationToken);

        var metodos = await contexto.MetodosPago.AsNoTracking().ToDictionaryAsync(m => m.Id, m => m.Nombre, cancellationToken);
        var canales = await contexto.CanalesVenta.AsNoTracking()
            .ToDictionaryAsync(c => c.Id, c => new { c.Nombre, c.EsVirtual }, cancellationToken);
        var idsVendidos = lineas.Select(l => l.PresentacionId).Distinct().ToList();
        var categoriaDe = await (
            from presentacion in contexto.Presentaciones.AsNoTracking()
            join producto in contexto.Productos on presentacion.ProductoId equals producto.Id
            where idsVendidos.Contains(presentacion.Id)
            select new
            {
                presentacion.Id,
                Categoria = contexto.Categorias.Where(c => c.Id == producto.CategoriaId).Select(c => c.Nombre).FirstOrDefault(),
            })
            .ToDictionaryAsync(p => p.Id, p => p.Categoria ?? SinCategoria, cancellationToken);

        var indicadores = new IndicadoresDeBalance(
            VentasBrutas: Sumar(ventas.Select(v => v.TotalBruto)),
            Comisiones: Sumar(ventas.Select(v => v.Comision)),
            CostoVendido: Sumar(lineas.Select(l => l.CostoUnitario * l.Cantidad)),
            GastosFijos: Sumar(gastos.Where(g => g.Tipo == TipoGasto.Fijo).Select(g => g.Valor)),
            GastosVariables: Sumar(gastos.Where(g => g.Tipo == TipoGasto.Variable).Select(g => g.Valor)),
            Compras: Sumar(compras.Select(c => c.CargosAdicionales + Sumar(c.Lineas.Select(l => l.CostoUnitario * l.Cantidad)))),
            DineroRecibido: Sumar(pagos.Select(p => p.Monto)),
            PorCobrar: Sumar(saldos),
            UnidadesEnStock: inventario.Sum(p => p.Unidades),
            InventarioACosto: Sumar(inventario.Select(p => p.Costo * p.Unidades)),
            InventarioAPrecioDeVenta: Sumar(inventario.Select(p => p.PrecioVenta * p.Unidades)));

        return new DatosDelPeriodo(
            indicadores,
            [.. pagos.GroupBy(p => p.MetodoPagoId)
                .Select(g => new MontoPorEtiqueta(metodos.GetValueOrDefault(g.Key, string.Empty), Sumar(g.Select(p => p.Monto)).Valor))
                .OrderByDescending(m => m.Monto)],
            [.. ventas.GroupBy(v => v.CanalVentaId)
                .Select(g => new VentasPorCanal(
                    canales[g.Key].Nombre, canales[g.Key].EsVirtual, Sumar(g.Select(v => v.TotalBruto)).Valor))
                .OrderByDescending(c => c.Monto)],
            [.. ventas.GroupBy(v => DateOnly.FromDateTime(v.Fecha))
                .Select(g => new VentasDelDia(g.Key, Sumar(g.Select(v => v.TotalBruto)).Valor))
                .OrderBy(d => d.Dia)],
            [.. lineas.GroupBy(l => categoriaDe.GetValueOrDefault(l.PresentacionId, SinCategoria))
                .Select(g => new MontoPorEtiqueta(g.Key, Sumar(g.Select(l => l.PrecioUnitario * l.Cantidad)).Valor))
                .OrderByDescending(c => c.Monto)]);
    }

    // Lo que se debía al cierre (RF-BAL-05): ventas a crédito hechas hasta esa fecha y no anuladas todavía, menos los
    // pagos recibidos hasta esa fecha y no anulados todavía. Una venta de contado nunca tiene saldo.
    private static async Task<List<Money>> SaldosAlCierreAsync(
        LedgerDbContext contexto, DateTime fin, CancellationToken cancellationToken)
    {
        var ventas = await contexto.Ventas.AsNoTracking()
            .Where(v => v.Condicion == CondicionDePago.Credito && v.Fecha < fin && (!v.Anulada || v.FechaAnulacion >= fin))
            .Select(v => new
            {
                v.TotalBruto,
                Pagos = v.Pagos
                    .Where(p => p.Fecha < fin && (!p.Anulado || p.FechaAnulacion >= fin))
                    .Select(p => p.Monto)
                    .ToList(),
            })
            .ToListAsync(cancellationToken);
        return [.. ventas.Select(v => v.TotalBruto - Sumar(v.Pagos))];
    }

    // El inventario al cierre sale del último movimiento del kardex de cada presentación antes de esa fecha: su stock
    // y su precio real promedio. El precio de venta, que es del producto, solo se conoce el de hoy.
    private static async Task<List<(int Unidades, Money Costo, Money PrecioVenta)>> InventarioAlCierreAsync(
        LedgerDbContext contexto, DateTime fin, CancellationToken cancellationToken)
    {
        var presentaciones = await (
            from presentacion in contexto.Presentaciones.AsNoTracking()
            join producto in contexto.Productos on presentacion.ProductoId equals producto.Id
            select new
            {
                Unidades = contexto.MovimientosInventario
                    .Where(m => m.PresentacionId == presentacion.Id && m.Fecha < fin)
                    .OrderByDescending(m => m.Fecha).ThenByDescending(m => m.Id)
                    .Select(m => m.StockResultante)
                    .FirstOrDefault(),
                CostoAlCierre = contexto.MovimientosInventario
                    .Where(m => m.PresentacionId == presentacion.Id && m.Fecha < fin)
                    .OrderByDescending(m => m.Fecha).ThenByDescending(m => m.Id)
                    .Select(m => m.CostoPromedioResultante)
                    .FirstOrDefault(),
                producto.PrecioVenta,
            })
            .ToListAsync(cancellationToken);
        return [.. presentaciones.Where(p => p.Unidades > 0).Select(p => (p.Unidades, p.CostoAlCierre, p.PrecioVenta))];
    }

    private static Money Sumar(IEnumerable<Money> montos) => montos.Aggregate(Money.Cero, (total, monto) => total + monto);
}
