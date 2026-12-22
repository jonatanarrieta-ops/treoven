using Ledger.Application.Balance;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;

namespace Ledger.Application.Inicio;

public sealed record ProductoPorReponer(Guid Id, string Nombre, string? ImagenId, int Stock, int? Minimo);

// Hoy: el día con el que se calculó todo lo demás. El mes va completo, como en Balance. Ganancia anterior nula = el mes pasado no tuvo ventas ni gastos.
public sealed record ResumenDeInicio(
    DateOnly Hoy,
    decimal VendidoHoy,
    int VentasDeHoy,
    decimal VendidoDelMes,
    decimal GananciaDelMes,
    decimal? GananciaDelMesAnterior,
    decimal PorCobrar,
    int ClientesQueDeben,
    int ClientesVencidos,
    IReadOnlyList<VentasDelDia> UltimosDias,
    IReadOnlyList<ProductoPorReponer> PorReponer,
    bool HayVentas);

public interface IServicioDeInicio
{
    Task<ResumenDeInicio> ObtenerAsync(CancellationToken cancellationToken = default);
}

public sealed class ServicioDeInicio(
    IConsultaDeBalance balance,
    IConsultaDeVentas ventas,
    IConsultaDeClientes clientes,
    IProductoRepository productos,
    TimeProvider reloj) : IServicioDeInicio
{
    private const int DiasRecientes = 14;

    // Cada cifra sale de la misma consulta que usa su pantalla (Ventas, Clientes, Balance, Productos): así coinciden.
    public async Task<ResumenDeInicio> ObtenerAsync(CancellationToken cancellationToken = default)
    {
        var hoy = DateOnly.FromDateTime(reloj.GetLocalNow().DateTime);
        var inicioDelMes = new DateOnly(hoy.Year, hoy.Month, 1);
        var finDelMes = inicioDelMes.AddMonths(1).AddDays(-1);
        var (inicioAnterior, finAnterior) = ServicioDeBalance.PeriodoAnterior(inicioDelMes, finDelMes);

        var delMes = await balance.CalcularAsync(inicioDelMes, finDelMes, cancellationToken);
        var delAnterior = await balance.CalcularAsync(inicioAnterior, finAnterior, cancellationToken);
        var deHoy = await ventas.BuscarAsync(new FiltroVentas(Desde: hoy, Hasta: hoy), cancellationToken);
        var cartera = await clientes.BuscarAsync(new FiltroClientes(SoloQueDeben: true), hoy, cancellationToken);

        return new ResumenDeInicio(
            hoy,
            deHoy.TotalVendido,
            deHoy.Ventas.Count(v => !v.Anulada),
            delMes.Indicadores.VentasBrutas.Valor,
            delMes.Indicadores.UtilidadNeta.Valor,
            delAnterior.Indicadores.TieneMovimientos ? delAnterior.Indicadores.UtilidadNeta.Valor : null,
            cartera.PorCobrar,
            cartera.ClientesQueDeben,
            cartera.ClientesVencidos,
            // Un mes tiene al menos 28 días: entre los dos caben siempre los días recientes.
            UltimosDias([.. delAnterior.PorDia, .. delMes.PorDia], hoy),
            PorReponer(await productos.BuscarAsync(new FiltroProductos(), cancellationToken)),
            await ventas.HayVentasAsync(cancellationToken));
    }

    private static IReadOnlyList<VentasDelDia> UltimosDias(IEnumerable<VentasDelDia> conVentas, DateOnly hoy)
    {
        var montos = conVentas.ToDictionary(d => d.Dia, d => d.Monto);
        return [.. Enumerable.Range(1 - DiasRecientes, DiasRecientes)
            .Select(i => hoy.AddDays(i))
            .Select(dia => new VentasDelDia(dia, montos.GetValueOrDefault(dia)))];
    }

    private static IReadOnlyList<ProductoPorReponer> PorReponer(IEnumerable<ProductoResumen> productos) =>
    [
        .. productos
            .Where(p => p.StockBajo || p.StockActual <= 0)
            .OrderBy(ParteDelMinimo)
            .ThenBy(p => p.Nombre, StringComparer.CurrentCulture)
            .Select(p => new ProductoPorReponer(p.Id, p.Nombre, p.ImagenId, p.StockActual, p.StockMinimo)),
    ];

    // Lo que queda frente a su mínimo: 1 de 10 urge más que 1 de 2. Lo agotado es cero, tenga mínimo o no.
    private static decimal ParteDelMinimo(ProductoResumen producto) =>
        producto.StockActual > 0 && producto.StockMinimo is > 0 and int minimo ? (decimal)producto.StockActual / minimo : 0;
}
