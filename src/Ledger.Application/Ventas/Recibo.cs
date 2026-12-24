namespace Ledger.Application.Ventas;

public sealed record LineaDeRecibo(string Producto, int Cantidad, decimal PrecioUnitario, decimal Subtotal);

public sealed record AnulacionDeRecibo(DateTime Fecha, string Motivo);

public sealed record AbonoDelRecibo(DateTime FechaDeLaVenta, int NumeroDeVenta, decimal YaPagado);

// Lo que dice un recibo, con las cuentas de ese momento (ADR-0014). Lineas vacía y Abono con valor: es un recibo de abono.
// PagoAnulado: cuándo se anuló el pago hecho al vender, si se anuló después; solo en el recibo de venta.
public sealed record Recibo(
    string Numero,
    DateTime Fecha,
    bool ConHora,
    string? Cliente,
    IReadOnlyList<LineaDeRecibo> Lineas,
    AbonoDelRecibo? Abono,
    decimal Total,
    decimal Pagado,
    string? Metodo,
    decimal Saldo,
    DateOnly? FechaAcordada,
    DateTime? PagoAnulado,
    AnulacionDeRecibo? Anulacion)
{
    public string Titulo => Abono is null ? "Recibo de venta" : "Recibo de abono";

    public static Recibo DeLaVenta(VentaDetalle venta)
    {
        ArgumentNullException.ThrowIfNull(venta);

        var inicial = venta.Pagos.FirstOrDefault(p => p.EsDeLaVenta(venta));
        decimal pagado = inicial?.Monto ?? 0m;
        return new Recibo(
            $"{venta.Numero}",
            venta.Fecha,
            ConHora: true,
            venta.Cliente,
            [.. venta.Lineas.Select(l => new LineaDeRecibo(l.Producto, l.Cantidad, l.PrecioUnitario, l.Subtotal))],
            Abono: null,
            venta.Bruto,
            pagado,
            inicial?.Metodo,
            venta.Bruto - pagado,
            venta.FechaAcordada,
            inicial?.FechaAnulacion,
            AnulacionDe(venta));
    }

    public static Recibo DelAbono(VentaDetalle venta, Guid pagoId)
    {
        string numero = NumeroDelAbono(venta, pagoId)
            ?? throw new ArgumentException("El pago hecho al vender va en el recibo de la venta.", nameof(pagoId));

        var abono = venta.Pagos.First(p => p.Id == pagoId);
        decimal yaPagado = EnOrden(venta, venta.Pagos)
            .TakeWhile(p => p.Id != pagoId)
            .Where(p => p.FechaAnulacion is null || p.FechaAnulacion > abono.Registrado)
            .Sum(p => p.Monto);
        return new Recibo(
            numero,
            abono.Fecha,
            abono.ConHora,
            venta.Cliente,
            Lineas: [],
            new AbonoDelRecibo(venta.Fecha, venta.Numero, yaPagado),
            venta.Bruto,
            abono.Monto,
            abono.Metodo,
            venta.Bruto - yaPagado - abono.Monto,
            venta.FechaAcordada,
            PagoAnulado: null,
            abono.Anulado ? new AnulacionDeRecibo(abono.FechaAnulacion!.Value, abono.MotivoAnulacion!) : AnulacionDe(venta));
    }

    // Nulo en el pago hecho al vender. Los anulados también cuentan: así un número nunca cambia ni se repite.
    public static string? NumeroDelAbono(VentaDetalle venta, Guid pagoId)
    {
        ArgumentNullException.ThrowIfNull(venta);

        var pago = venta.Pagos.FirstOrDefault(p => p.Id == pagoId)
            ?? throw new ArgumentException("El pago no es de esta venta.", nameof(pagoId));
        if (pago.EsDeLaVenta(venta))
        {
            return null;
        }

        int anteriores = EnOrden(venta, venta.Pagos.Where(p => !p.EsDeLaVenta(venta))).TakeWhile(p => p.Id != pagoId).Count();
        return $"{venta.Numero}-{anteriores + 1}";
    }

    // El hecho al vender siempre va primero, aunque después le hayan atrasado la hora al computador.
    private static IEnumerable<PagoRegistrado> EnOrden(VentaDetalle venta, IEnumerable<PagoRegistrado> pagos) =>
        pagos.OrderByDescending(p => p.EsDeLaVenta(venta)).ThenBy(p => p.Registrado).ThenBy(p => p.Id);

    private static AnulacionDeRecibo? AnulacionDe(VentaDetalle venta) =>
        venta.Anulada ? new AnulacionDeRecibo(venta.FechaAnulacion!.Value, venta.MotivoAnulacion!) : null;
}
