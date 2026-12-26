using Treoven.Application.Common;
using Treoven.Application.Ventas;
using Treoven.Desktop.Common;

namespace Treoven.Desktop.Ventas.Lista;

public sealed record TextosDeRecibo(string Titulo, string Detalle)
{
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
        bool sigueIgual = recibo.Anulacion is null && recibo.Saldo == venta.Saldo;
        string queda = recibo.Saldo == 0 ? "la venta quedó pagada"
            : $"{(sigueIgual ? "debe" : "debía")} {FormatoMoneda.Formatear(recibo.Saldo)}";
        var dia = DateOnly.FromDateTime(recibo.Fecha);
        string cuando = Cercano(dia, hoy) is { } cercano ? $"de {cercano}" : $"del {FechasEnTexto.DiaEnFrase(dia, hoy)}";
        return $"El abono {cuando}: pagó {FormatoMoneda.Formatear(recibo.Pagado)} y {queda}";
    }

    private static string? Cercano(DateOnly dia, DateOnly hoy) =>
        FechasEnTexto.Cercano(dia, hoy) is { } cercano ? PrimeraLetra.EnMinuscula(cercano) : null;
}
