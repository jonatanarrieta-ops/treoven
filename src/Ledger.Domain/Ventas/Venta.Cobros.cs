using Ledger.Domain.Common;

namespace Ledger.Domain.Ventas;

// Abonos de las ventas a crédito (RF-CRE-01 a 03, 07 y 08). El saldo siempre es bruto − pagos vigentes.
public sealed partial class Venta
{
    public Resultado<Pago> RegistrarAbono(Money monto, FormaDePago forma, DateOnly fecha, DateTime ahora)
    {
        ArgumentNullException.ThrowIfNull(forma);

        if (Anulada)
        {
            return Resultado.Fallo<Pago>("La venta está anulada: no recibe abonos.");
        }

        if (Saldo == Money.Cero)
        {
            return Resultado.Fallo<Pago>("Esta venta ya está pagada.");
        }

        if (monto <= Money.Cero)
        {
            return Resultado.Fallo<Pago>("El abono debe ser mayor que cero.");
        }

        if (monto > Saldo)
        {
            return Resultado.Fallo<Pago>("El abono no puede ser mayor que lo que se debe.");
        }

        if (fecha < DateOnly.FromDateTime(Fecha))
        {
            return Resultado.Fallo<Pago>("La fecha del abono no puede ser anterior a la venta.");
        }

        if (fecha > DateOnly.FromDateTime(ahora))
        {
            return Resultado.Fallo<Pago>("La fecha del abono no puede ser futura.");
        }

        // Un abono de hoy guarda la hora real; uno de otro día, el inicio de ese día.
        var momento = fecha == DateOnly.FromDateTime(ahora) ? ahora : fecha.ToDateTime(TimeOnly.MinValue);
        var pago = new Pago(monto, forma, momento, ahora);
        _pagos.Add(pago);
        Saldo -= monto;
        return Resultado.Exito(pago);
    }

    // Registra de una vez lo que falta (la venta queda pagada).
    public Resultado<Pago> Saldar(FormaDePago forma, DateOnly fecha, DateTime ahora) =>
        RegistrarAbono(Saldo, forma, fecha, ahora);

    public Resultado AnularAbono(Guid pagoId, string? motivo, DateTime ahora)
    {
        if (Anulada)
        {
            return Resultado.Fallo("La venta está anulada.");
        }

        var pago = _pagos.FirstOrDefault(p => p.Id == pagoId);
        if (pago is null || pago.Anulado)
        {
            return Resultado.Fallo("El abono no existe o ya está anulado.");
        }

        if (Condicion == CondicionDePago.Contado)
        {
            return Resultado.Fallo("El pago de una venta de contado no se anula: si hubo un error, anule la venta.");
        }

        var validacion = ValidarMotivo(motivo, Pago.LongitudMaximaMotivo);
        if (!validacion.EsExitoso)
        {
            return validacion;
        }

        pago.Anular(motivo!.Trim(), ahora);
        Saldo += pago.Monto;
        return Resultado.Exito();
    }

    private static Resultado ValidarMotivo(string? motivo, int longitudMaxima)
    {
        if (string.IsNullOrWhiteSpace(motivo))
        {
            return Resultado.Fallo("Escriba el motivo de la anulación.");
        }

        return motivo.Trim().Length > longitudMaxima
            ? Resultado.Fallo($"El motivo no puede tener más de {longitudMaxima} caracteres.")
            : Resultado.Exito();
    }
}
