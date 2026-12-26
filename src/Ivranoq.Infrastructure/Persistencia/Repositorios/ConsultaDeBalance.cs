using Ivranoq.Application.Balance;
using Ivranoq.Domain.Balance;
using Ivranoq.Domain.Common;
using Ivranoq.Domain.Gastos;
using Ivranoq.Domain.Ventas;
using Microsoft.EntityFrameworkCore;

namespace Ivranoq.Infrastructure.Persistencia.Repositorios;

public sealed class ConsultaDeBalance(IDbContextFactory<IvranoqDbContext> fabrica) : IConsultaDeBalance
{
    private const string SinCategoria = "Sin categoría";

    public async Task<IndicadoresDeBalance> CalcularIndicadoresAsync(
        DateOnly desde, DateOnly hasta, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return (await LeerAsync(contexto, desde, hasta, cancellationToken)).Indicadores;
    }

    public async Task<DatosDelPeriodo> CalcularAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var (indicadores, ventas, pagos) = await LeerAsync(contexto, desde, hasta, cancellationToken);
        return new DatosDelPeriodo(
            indicadores,
            await PorMetodoAsync(contexto, pagos, cancellationToken),
            await PorCanalAsync(contexto, ventas, cancellationToken),
            [.. ventas.GroupBy(v => DateOnly.FromDateTime(v.Fecha))
                .Select(g => new VentasDelDia(g.Key, Sumar(g.Select(v => v.TotalBruto)).Valor))
                .OrderBy(d => d.Dia)],
            await PorCategoriaAsync(contexto, [.. ventas.SelectMany(v => v.Lineas)], cancellationToken));
    }

    private static async Task<(IndicadoresDeBalance Indicadores, List<VentaLeida> Ventas, List<PagoLeido> Pagos)> LeerAsync(
        IvranoqDbContext contexto, DateOnly desde, DateOnly hasta, CancellationToken cancellationToken)
    {
        var inicio = desde.ToDateTime(TimeOnly.MinValue);
        var fin = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var ventas = await VentasDelPeriodoAsync(contexto, inicio, fin, cancellationToken);
        var pagos = await PagosDelPeriodoAsync(contexto, inicio, fin, cancellationToken);
        return (await ResumirAsync(contexto, desde, hasta, ventas, pagos, cancellationToken), ventas, pagos);
    }

    private static Task<List<VentaLeida>> VentasDelPeriodoAsync(
        IvranoqDbContext contexto, DateTime inicio, DateTime fin, CancellationToken cancellationToken) =>
        contexto.Ventas.AsNoTracking()
            .Where(v => !v.Anulada && v.Fecha >= inicio && v.Fecha < fin)
            .Select(v => new VentaLeida(
                v.Fecha,
                v.CanalVentaId,
                v.TotalBruto,
                v.Comision,
                v.Lineas.Select(l => new LineaLeida(l.PresentacionId, l.Cantidad, l.PrecioUnitario, l.CostoUnitario)).ToList()))
            .ToListAsync(cancellationToken);

    private static Task<List<PagoLeido>> PagosDelPeriodoAsync(
        IvranoqDbContext contexto, DateTime inicio, DateTime fin, CancellationToken cancellationToken) =>
        contexto.Ventas.AsNoTracking()
            .Where(v => !v.Anulada)
            .SelectMany(v => v.Pagos)
            .Where(p => !p.Anulado && p.Fecha >= inicio && p.Fecha < fin)
            .Select(p => new PagoLeido(p.MetodoPagoId, p.Monto))
            .ToListAsync(cancellationToken);

    private static async Task<IndicadoresDeBalance> ResumirAsync(
        IvranoqDbContext contexto,
        DateOnly desde,
        DateOnly hasta,
        List<VentaLeida> ventas,
        List<PagoLeido> pagos,
        CancellationToken cancellationToken)
    {
        var fin = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var gastos = await contexto.Gastos.AsNoTracking()
            .Where(g => g.Fecha >= desde && g.Fecha <= hasta)
            .Select(g => new { g.Tipo, g.Valor })
            .ToListAsync(cancellationToken);
        var compras = await contexto.Compras.AsNoTracking()
            .Where(c => !c.Anulada && c.Fecha >= desde && c.Fecha <= hasta)
            .Select(c => new { c.CargosAdicionales, Lineas = c.Lineas.Select(l => new { l.Cantidad, l.CostoUnitario }).ToList() })
            .ToListAsync(cancellationToken);
        var saldos = await SaldosAlCierreAsync(contexto, fin, cancellationToken);
        var inventario = await InventarioAlCierreAsync(contexto, fin, cancellationToken);

        return new IndicadoresDeBalance(
            VentasBrutas: Sumar(ventas.Select(v => v.TotalBruto)),
            Comisiones: Sumar(ventas.Select(v => v.Comision)),
            CostoVendido: Sumar(ventas.SelectMany(v => v.Lineas).Select(l => l.CostoUnitario * l.Cantidad)),
            GastosFijos: Sumar(gastos.Where(g => g.Tipo == TipoGasto.Fijo).Select(g => g.Valor)),
            GastosVariables: Sumar(gastos.Where(g => g.Tipo == TipoGasto.Variable).Select(g => g.Valor)),
            Compras: Sumar(compras.Select(c => c.CargosAdicionales + Sumar(c.Lineas.Select(l => l.CostoUnitario * l.Cantidad)))),
            DineroRecibido: Sumar(pagos.Select(p => p.Monto)),
            PorCobrar: Sumar(saldos),
            UnidadesEnStock: inventario.Sum(p => p.Unidades),
            InventarioACosto: Sumar(inventario.Select(p => p.Costo * p.Unidades)),
            InventarioAPrecioDeVenta: Sumar(inventario.Select(p => p.PrecioVenta * p.Unidades)));
    }

    private static async Task<IReadOnlyList<MontoPorEtiqueta>> PorMetodoAsync(
        IvranoqDbContext contexto, List<PagoLeido> pagos, CancellationToken cancellationToken)
    {
        var metodos = await contexto.MetodosPago.AsNoTracking().ToDictionaryAsync(m => m.Id, m => m.Nombre, cancellationToken);
        return
        [
            .. pagos.GroupBy(p => p.MetodoPagoId)
                .Select(g => new MontoPorEtiqueta(metodos.GetValueOrDefault(g.Key, string.Empty), Sumar(g.Select(p => p.Monto)).Valor))
                .OrderByDescending(m => m.Monto),
        ];
    }

    private static async Task<IReadOnlyList<MontoPorEtiqueta>> PorCanalAsync(
        IvranoqDbContext contexto, List<VentaLeida> ventas, CancellationToken cancellationToken)
    {
        var canales = await contexto.CanalesVenta.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Nombre, cancellationToken);
        return
        [
            .. ventas.GroupBy(v => v.CanalVentaId)
                .Select(g => new MontoPorEtiqueta(canales[g.Key], Sumar(g.Select(v => v.TotalBruto)).Valor))
                .OrderByDescending(c => c.Monto),
        ];
    }

    private static async Task<IReadOnlyList<MontoPorEtiqueta>> PorCategoriaAsync(
        IvranoqDbContext contexto, List<LineaLeida> lineas, CancellationToken cancellationToken)
    {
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
        return
        [
            .. lineas.GroupBy(l => categoriaDe.GetValueOrDefault(l.PresentacionId, SinCategoria))
                .Select(g => new MontoPorEtiqueta(g.Key, Sumar(g.Select(l => l.PrecioUnitario * l.Cantidad)).Valor))
                .OrderByDescending(c => c.Monto),
        ];
    }

    // Lo que se anuló después de esa fecha todavía contaba ese día (RF-BAL-05).
    private static async Task<List<Money>> SaldosAlCierreAsync(
        IvranoqDbContext contexto, DateTime fin, CancellationToken cancellationToken)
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

    // Lo que no se ha movido después vale lo que hay ahora, porque con el reloj atrasado el último movimiento por fecha
    // no es el último que se hizo.
    // Del precio de venta solo se conoce el de hoy.
    private static async Task<List<(int Unidades, Money Costo, Money PrecioVenta)>> InventarioAlCierreAsync(
        IvranoqDbContext contexto, DateTime fin, CancellationToken cancellationToken)
    {
        var presentaciones = await (
            from presentacion in contexto.Presentaciones.AsNoTracking()
            join producto in contexto.Productos on presentacion.ProductoId equals producto.Id
            select new
            {
                SeMovioDespues = contexto.MovimientosInventario.Any(m => m.PresentacionId == presentacion.Id && m.Fecha >= fin),
                presentacion.StockActual,
                presentacion.Costo,
                UnidadesAlCierre = contexto.MovimientosInventario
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
        return
        [
            .. presentaciones
                .Select(p => p.SeMovioDespues
                    ? (Unidades: p.UnidadesAlCierre, Costo: p.CostoAlCierre, p.PrecioVenta)
                    : (Unidades: p.StockActual, p.Costo, p.PrecioVenta))
                .Where(p => p.Unidades > 0),
        ];
    }

    private static Money Sumar(IEnumerable<Money> montos) => montos.Aggregate(Money.Cero, (total, monto) => total + monto);

    private sealed record VentaLeida(DateTime Fecha, Guid CanalVentaId, Money TotalBruto, Money Comision, List<LineaLeida> Lineas);

    private sealed record LineaLeida(Guid PresentacionId, int Cantidad, Money PrecioUnitario, Money CostoUnitario);

    private sealed record PagoLeido(Guid MetodoPagoId, Money Monto);
}
