using Ledger.Domain.Common;

namespace Ledger.Domain.Ventas;

// Unifica el pago de contado y los abonos de una venta a crédito.
// Un abono registrado por error no se borra: se anula con motivo (RF-CRE-08).
public sealed class Pago : Entidad
{
    public const int LongitudMaximaNota = 200;
    public const int LongitudMaximaMotivo = 200;

    internal Pago(Money monto, Guid metodoPagoId, DateTime fecha)
    {
        Monto = monto;
        MetodoPagoId = metodoPagoId;
        Fecha = fecha;
    }

    private Pago()
    {
    }

    public Guid VentaId { get; private set; }

    public DateTime Fecha { get; private set; }

    public Money Monto { get; private set; }

    public Guid MetodoPagoId { get; private set; }

    public string? Nota { get; private set; }

    public bool Anulado { get; private set; }

    public DateTime? FechaAnulacion { get; private set; }

    public string? MotivoAnulacion { get; private set; }

    internal void Anular(string motivo, DateTime ahora)
    {
        Anulado = true;
        FechaAnulacion = ahora;
        MotivoAnulacion = motivo;
    }

    internal void CambiarMetodo(Guid metodoPagoId) => MetodoPagoId = metodoPagoId;
}
