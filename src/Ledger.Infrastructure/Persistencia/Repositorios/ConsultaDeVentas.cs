using System.Globalization;
using Ledger.Application.Ventas;
using Ledger.Domain.Common;
using Ledger.Domain.Ventas;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

// Lecturas de "Ventas": listado con filtros, totales y detalle.
public sealed class ConsultaDeVentas(IDbContextFactory<LedgerDbContext> fabrica) : IConsultaDeVentas
{
    private const int MaximoProductosEnResumen = 2;
    private const int MaximoFotosPorVenta = 3;

    public async Task<ResultadoDeVentas> BuscarAsync(FiltroVentas filtro, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);

        var filas = await Filtrar(contexto.Ventas.AsNoTracking(), filtro)
            .OrderByDescending(v => v.Fecha)
            .ThenByDescending(v => v.Id)
            .Select(v => new
            {
                v.Id, v.Numero, v.Fecha, Cliente = v.Cliente == null ? null : v.Cliente.Nombre, v.CanalVentaId, v.Condicion,
                v.TotalBruto, v.Comision, v.Saldo, v.Anulada,
                Lineas = v.Lineas.OrderBy(l => l.Id).Select(l => new { l.PresentacionId, l.NombreProducto, l.Cantidad }).ToList(),
            })
            .ToListAsync(cancellationToken);

        var canales = await contexto.CanalesVenta.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Nombre, cancellationToken);
        var fotos = await LeerFotosAsync(
            contexto,
            [.. filas.SelectMany(f => f.Lineas.Take(MaximoFotosPorVenta)).Select(l => l.PresentacionId).Distinct()],
            cancellationToken);
        var ventas = filas.Select(f => new VentaResumen(
            f.Id,
            f.Numero,
            f.Fecha,
            f.Cliente,
            canales.GetValueOrDefault(f.CanalVentaId, string.Empty),
            f.Condicion,
            ResumirProductos(f.Lineas.Select(l => (l.NombreProducto, l.Cantidad)).ToList()),
            f.TotalBruto.Valor,
            f.Comision.Valor,
            f.Saldo.Valor,
            f.Anulada,
            [.. f.Lineas.Take(MaximoFotosPorVenta).Select(l => new ProductoDeVenta(
                l.NombreProducto, fotos.GetValueOrDefault(l.PresentacionId)))])).ToList();

        var cartera = await contexto.Ventas.AsNoTracking()
            .Where(v => !v.Anulada && v.Saldo != Money.Cero)
            .Select(v => new { v.ClienteId, v.Saldo })
            .ToListAsync(cancellationToken);

        return new ResultadoDeVentas(
            ventas,
            ventas.Where(v => !v.Anulada).Sum(v => v.Bruto),
            cartera.Sum(v => v.Saldo.Valor),
            cartera.Select(v => v.ClienteId).Distinct().Count());
    }

    public async Task<bool> HayVentasAsync(CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        return await contexto.Ventas.AsNoTracking().AnyAsync(v => !v.Anulada, cancellationToken);
    }

    public async Task<VentaDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);
        var venta = await contexto.Ventas.AsNoTracking()
            .Include(v => v.Lineas)
            .Include(v => v.Pagos)
            .Include(v => v.Cliente)
            .AsSplitQuery()
            .SingleOrDefaultAsync(v => v.Id == id, cancellationToken);
        if (venta is null)
        {
            return null;
        }

        var ids = venta.Lineas.Select(l => l.PresentacionId).ToList();
        var productos = await (
            from presentacion in contexto.Presentaciones.AsNoTracking()
            join producto in contexto.Productos on presentacion.ProductoId equals producto.Id
            where ids.Contains(presentacion.Id)
            select new { presentacion.Id, ProductoId = producto.Id, producto.ImagenId })
            .ToDictionaryAsync(p => p.Id, cancellationToken);
        var canal = await contexto.CanalesVenta.AsNoTracking()
            .Where(c => c.Id == venta.CanalVentaId).Select(c => c.Nombre).SingleAsync(cancellationToken);
        var metodos = await contexto.MetodosPago.AsNoTracking().ToDictionaryAsync(m => m.Id, m => m.Nombre, cancellationToken);

        return new VentaDetalle(
            venta.Id,
            venta.Numero,
            venta.Fecha,
            venta.Cliente?.Nombre,
            venta.Cliente?.Contacto,
            canal,
            venta.CanalVentaId,
            venta.Condicion,
            venta.TotalBruto.Valor,
            venta.PorcentajeComision.Valor,
            venta.Comision.Valor,
            venta.Saldo.Valor,
            venta.Anulada,
            venta.FechaAnulacion,
            venta.MotivoAnulacion,
            [.. venta.Lineas.OrderBy(l => l.Id).Select(l => new LineaVendida(
                productos[l.PresentacionId].ProductoId, l.NombreProducto, l.Cantidad, l.PrecioUnitario.Valor,
                productos[l.PresentacionId].ImagenId))],
            [.. venta.Pagos.OrderBy(p => p.Fecha).ThenBy(p => p.Id).Select(p => new PagoRegistrado(
                p.Id, p.Fecha, p.Monto.Valor, metodos.GetValueOrDefault(p.MetodoPagoId, string.Empty), p.MetodoPagoId,
                p.Anulado, p.MotivoAnulacion))],
            venta.FechaAcordada);
    }

    private static IQueryable<Venta> Filtrar(IQueryable<Venta> ventas, FiltroVentas filtro)
    {
        ventas = filtro.Estado switch
        {
            EstadoVenta.Pagada => ventas.Where(v => !v.Anulada && v.Saldo == Money.Cero),
            EstadoVenta.ConSaldo => ventas.Where(v => !v.Anulada && v.Saldo != Money.Cero),
            EstadoVenta.Anulada => ventas.Where(v => v.Anulada),
            _ => ventas,
        };

        if (filtro.ClienteId is Guid clienteId)
        {
            ventas = ventas.Where(v => v.ClienteId == clienteId);
        }

        if (filtro.Desde is DateOnly desde)
        {
            var inicio = desde.ToDateTime(TimeOnly.MinValue);
            ventas = ventas.Where(v => v.Fecha >= inicio);
        }

        // El día "hasta" se incluye completo.
        if (filtro.Hasta is DateOnly hasta)
        {
            var fin = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
            ventas = ventas.Where(v => v.Fecha < fin);
        }

        string texto = filtro.Texto?.Trim() ?? string.Empty;
        if (texto.Length > 0)
        {
            string nombre = TextoDeBusqueda.Normalizar(texto);
            ventas = int.TryParse(texto.TrimStart('#'), NumberStyles.None, CultureInfo.InvariantCulture, out int numero)
                ? ventas.Where(v => v.Numero == numero || (v.Cliente != null && v.Cliente.NombreBusqueda.Contains(nombre)))
                : ventas.Where(v => v.Cliente != null && v.Cliente.NombreBusqueda.Contains(nombre));
        }

        return ventas;
    }

    // Una sola lectura para todas las ventas de la lista.
    private static async Task<Dictionary<Guid, string?>> LeerFotosAsync(
        LedgerDbContext contexto, List<Guid> presentaciones, CancellationToken cancellationToken) =>
        await (
            from presentacion in contexto.Presentaciones.AsNoTracking()
            join producto in contexto.Productos on presentacion.ProductoId equals producto.Id
            where presentaciones.Contains(presentacion.Id)
            select new { presentacion.Id, producto.ImagenId })
            .ToDictionaryAsync(p => p.Id, p => (string?)p.ImagenId, cancellationToken);

    // "Libreta larga × 2, Termo acero y 2 más".
    private static string ResumirProductos(List<(string Nombre, int Cantidad)> lineas)
    {
        var primeras = lineas.Take(MaximoProductosEnResumen).Select(l => l.Cantidad == 1 ? l.Nombre : $"{l.Nombre} × {l.Cantidad}");
        string resumen = string.Join(", ", primeras);
        int resto = lineas.Count - MaximoProductosEnResumen;
        return resto > 0 ? $"{resumen} y {resto} más" : resumen;
    }
}
