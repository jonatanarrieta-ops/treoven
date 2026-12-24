using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Domain.Ventas;

namespace Ledger.Desktop.Ventas.Lista;

public enum TipoDeHito
{
    Pago,
    Falta,
    Anulado,
}

// Un punto de la línea de tiempo de una venta: lo que se pagó, lo que se anuló o lo que falta. Pago nulo: es lo que falta.
// El pago hecho al vender no tiene recibo propio: va en el de la venta.
public sealed record HitoDePago(
    TipoDeHito Tipo, string Titulo, string Cuando, decimal Monto, PagoRegistrado? Pago, bool TieneRecibo = false)
{
    public string NombreDelRecibo => $"Recibo del abono de {FormatoMoneda.Formatear(Monto)}";

    public string NombreAlAnular => $"Anular el abono de {FormatoMoneda.Formatear(Monto)}";

    public static IReadOnlyList<HitoDePago> De(VentaDetalle venta, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(venta);

        var hitos = venta.Pagos.Select(p => DelPago(venta, p, hoy));
        return venta is { Anulada: false, Saldo: > 0 } ? [.. hitos, LoQueFalta(venta, hoy)] : [.. hitos];
    }

    private static HitoDePago DelPago(VentaDetalle venta, PagoRegistrado pago, DateOnly hoy)
    {
        string titulo = $"{Nombre(venta, pago)} · {pago.Metodo}";
        string cuando = Momento(pago.Fecha, hoy);
        bool tieneRecibo = !pago.EsDeLaVenta(venta);
        return pago.Anulado
            ? new(TipoDeHito.Anulado, titulo, $"{cuando} · Anulado: {pago.MotivoAnulacion}", pago.Monto, pago, tieneRecibo)
            : new(TipoDeHito.Pago, titulo, cuando, pago.Monto, pago, tieneRecibo);
    }

    private static string Nombre(VentaDetalle venta, PagoRegistrado pago) =>
        venta.Condicion == CondicionDePago.Contado ? "Pago"
        : pago.EsDeLaVenta(venta) ? "Abono inicial"
        : "Abono";

    // Un abono de otro día se guarda sin hora: decir "12:00 a. m." sería inventarla.
    private static string Momento(DateTime fecha, DateOnly hoy) =>
        fecha.TimeOfDay == TimeSpan.Zero
            ? FechasEnTexto.DiaBreve(DateOnly.FromDateTime(fecha), hoy)
            : FechasEnTexto.Momento(fecha, hoy);

    private static HitoDePago LoQueFalta(VentaDetalle venta, DateOnly hoy) => new(
        TipoDeHito.Falta,
        "Saldo pendiente",
        venta.FechaAcordada is { } fecha ? $"Acordó pagar el {FechasEnTexto.DiaCorto(fecha, hoy)}" : "Sin fecha acordada",
        venta.Saldo,
        null);
}
