using Ledger.Application.Ventas;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ventas.Lista;

// Cuál es el recibo y cómo estaba la cuenta en ese momento, para reconocerlo sin abrirlo.
public sealed record TextosDeRecibo(string Titulo, string Detalle)
{
    // Pago nulo: el recibo de la venta.
    public static TextosDeRecibo De(VentaDetalle venta, Guid? pagoId, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(venta);

        var recibo = pagoId is { } pago ? Recibo.DelAbono(venta, pago) : Recibo.DeLaVenta(venta);
        return new(
            $"{recibo.Titulo} N° {recibo.Numero}",
            recibo.Abono is null ? DeLaVenta(recibo, hoy) : DelAbono(recibo, venta, hoy));
    }

    private static string DeLaVenta(Recibo recibo, DateOnly hoy)
    {
        string pagado = FormatoMoneda.Formatear(recibo.Pagado);
        string debia = $"debía {FormatoMoneda.Formatear(recibo.Saldo)}";
        string cuenta = recibo.Saldo == 0 ? $"pagó {pagado}"
            : recibo.Pagado == 0 ? debia
            : $"abonó {pagado} y {debia}";
        var dia = DateOnly.FromDateTime(recibo.Fecha);
        string cuando = Cercano(dia, hoy) ?? $"el {FechasEnTexto.DiaEnFrase(dia, hoy)}";
        return $"Como quedó {cuando}: {cuenta}";
    }

    private static string DelAbono(Recibo recibo, VentaDetalle venta, DateOnly hoy)
    {
        // Si después hubo otro abono, o se anuló, lo que quedó debiendo ya no es lo que debe.
        bool sigueIgual = recibo.Anulacion is null && recibo.Saldo == venta.Saldo;
        string queda = recibo.Saldo == 0 ? "la venta quedó pagada"
            : $"{(sigueIgual ? "debe" : "debía")} {FormatoMoneda.Formatear(recibo.Saldo)}";
        var dia = DateOnly.FromDateTime(recibo.Fecha);
        string cuando = Cercano(dia, hoy) is { } cercano ? $"de {cercano}" : $"del {FechasEnTexto.DiaEnFrase(dia, hoy)}";
        return $"El abono {cuando}: pagó {FormatoMoneda.Formatear(recibo.Pagado)} y {queda}";
    }

    private static string? Cercano(DateOnly dia, DateOnly hoy) =>
        dia == hoy ? "hoy" : dia == hoy.AddDays(-1) ? "ayer" : null;
}
