using System.Globalization;
using Ledger.Application.Inventario;
using Ledger.Domain.Inventario;

namespace Ledger.Desktop.Inventario;

// Cómo se nombra un movimiento de inventario.
public static class TextoDeMovimiento
{
    // Por la persona: "Venta a Carolina Ríos", "Compra a Textiles del Norte".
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

    // Por el número: "Venta N° 31", "Compra N° 12, Textiles del Norte".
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
        TipoMovimiento.AjustePositivo or TipoMovimiento.AjusteNegativo => $"Ajuste: {EnMinuscula(movimiento.Motivo)}",
        TipoMovimiento.AjusteDeCosto => "Cambio de precio real",
        _ => movimiento.Tipo.ToString(),
    };

    // El motivo sigue a los dos puntos: "Ajuste: conteo físico". Unas siglas ("DIAN") se dejan como están.
    private static string EnMinuscula(string? motivo) =>
        motivo is [var primera, var segunda, ..] && !char.IsUpper(segunda)
            ? char.ToLower(primera, CultureInfo.CurrentCulture) + motivo[1..]
            : motivo ?? string.Empty;
}
