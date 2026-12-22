using Ledger.Domain.Common;

namespace Ledger.Domain.Ventas;

// Unifica el pago de contado y los abonos de una venta a crédito.
// Un abono registrado por error no se borra: se anula con motivo (RF-CRE-08).
public sealed class Pago : Entidad
{
    public const int LongitudMaximaNota = 200;
    public const int LongitudMaximaMotivo = 200;

    internal Pago(Money monto, FormaDePago forma, DateTime fecha, DateTime registrado)
    {
        Monto = monto;
        MetodoPagoId = forma.MetodoPagoId;
        EnEfectivo = forma.EnEfectivo;
        Fecha = fecha;
        Registrado = registrado;
    }

    private Pago()
    {
    }

    public Guid VentaId { get; private set; }

    public DateTime Fecha { get; private set; }

    // El momento real en que se anotó, aunque Fecha sea de otro día. En el pago hecho al vender es la fecha de la venta.
    public DateTime Registrado { get; private set; }

    public Money Monto { get; private set; }

    public Guid MetodoPagoId { get; private set; }

    public bool EnEfectivo { get; private set; }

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

    // Con el mismo método no cambia nada: su marca pudo cambiar en Ajustes después de este pago.
    internal void CambiarForma(FormaDePago forma)
    {
        if (forma.MetodoPagoId != MetodoPagoId)
        {
            MetodoPagoId = forma.MetodoPagoId;
            EnEfectivo = forma.EnEfectivo;
        }
    }
}
