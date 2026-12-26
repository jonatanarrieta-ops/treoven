using Treoven.Application.Common;
using Treoven.Application.Inventario;
using Treoven.Domain.Inventario;

namespace Treoven.Desktop.Inventario;

public static class TextoDeMovimiento
{
    public static string Titulo(MovimientoDeKardex movimiento)
    {
        ArgumentNullException.ThrowIfNull(movimiento);
        string venta = movimiento.Contraparte is null ? "Venta de mostrador" : $"Venta a {movimiento.Contraparte}";
        string compra = $"Compra a {movimiento.Contraparte}";
        return movimiento.Tipo switch
        {
            TipoMovimiento.EntradaCompra => compra,
            TipoMovimiento.ReversionAnulacionCompra => $"{compra} (anulada)",
            TipoMovimiento.SalidaVenta => venta,
            TipoMovimiento.DevolucionAnulacionVenta => $"{venta} (anulada)",
            _ => SinContraparte(movimiento),
        };
    }

    public static string TituloConNumero(MovimientoDeKardex movimiento)
    {
        ArgumentNullException.ThrowIfNull(movimiento);
        string proveedor = movimiento.Contraparte is null ? string.Empty : $", {movimiento.Contraparte}";
        return movimiento.Tipo switch
        {
            TipoMovimiento.EntradaCompra => $"Compra N° {movimiento.NumeroCompra}{proveedor}",
            TipoMovimiento.ReversionAnulacionCompra => $"Compra N° {movimiento.NumeroCompra} anulada{proveedor}",
            TipoMovimiento.SalidaVenta => $"Venta N° {movimiento.NumeroVenta}",
            TipoMovimiento.DevolucionAnulacionVenta => $"Venta N° {movimiento.NumeroVenta} anulada",
            _ => SinContraparte(movimiento),
        };
    }

    private static string SinContraparte(MovimientoDeKardex movimiento) => movimiento.Tipo switch
    {
        TipoMovimiento.StockInicial => "Stock inicial",
        TipoMovimiento.AjustePositivo or TipoMovimiento.AjusteNegativo => $"Ajuste: {EnMedio(movimiento.Motivo ?? string.Empty)}",
        TipoMovimiento.AjusteDeCosto => "Cambio de precio real",
        _ => movimiento.Tipo.ToString(),
    };

    // Unas siglas ("DIAN") se dejan como están.
    private static string EnMedio(string motivo) =>
        motivo is [_, var segunda, ..] && !char.IsUpper(segunda) ? PrimeraLetra.EnMinuscula(motivo) : motivo;
}
