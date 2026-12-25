using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;

namespace Ledger.Domain.Ventas;

// Los productos y el total no se editan. Si hubo un error, la venta se anula y se hace de nuevo.
public sealed partial class Venta
{
    // Sus pagos dejan de contar porque la venta queda anulada (RF-CON-05 y 06).
    public Resultado<IReadOnlyList<MovimientoInventario>> Anular(
        string? motivo, IReadOnlyDictionary<Guid, Producto> productosPorPresentacion, DateTime ahora)
    {
        ArgumentNullException.ThrowIfNull(productosPorPresentacion);

        if (Anulada)
        {
            return Resultado.Fallo<IReadOnlyList<MovimientoInventario>>("La venta ya está anulada.");
        }

        var validacion = ValidarMotivo(motivo, LongitudMaximaMotivo);
        if (!validacion.EsExitoso)
        {
            return Resultado.Fallo<IReadOnlyList<MovimientoInventario>>(validacion.Error!);
        }

        string motivoLimpio = motivo!.Trim();
        var movimientos = _lineas
            .Select(l => productosPorPresentacion[l.PresentacionId].RegistrarDevolucionDeVenta(l, this, ahora, $"Venta anulada: {motivoLimpio}"))
            .ToList();

        Anulada = true;
        FechaAnulacion = ahora;
        MotivoAnulacion = motivoLimpio;
        return Resultado.Exito<IReadOnlyList<MovimientoInventario>>(movimientos);
    }

    public Resultado CorregirComision(Percentage? porcentaje)
    {
        if (Anulada)
        {
            return Resultado.Fallo("La venta está anulada.");
        }

        PorcentajeComision = porcentaje ?? Percentage.Cero;
        Comision = PorcentajeComision.AplicarA(TotalBruto);
        return Resultado.Exito();
    }

    public Resultado CambiarDatos(
        Cliente? cliente, Guid canalVentaId, FormaDePago? formaDeContado, DateOnly? fechaAcordada, DateOnly hoy)
    {
        if (Anulada)
        {
            return Resultado.Fallo("La venta está anulada.");
        }

        if (Condicion == CondicionDePago.Credito && cliente is null)
        {
            return Resultado.Fallo("Una venta a crédito necesita el cliente: escriba su nombre.");
        }

        // Una fecha ya vencida se conserva; solo se exige que no sea pasada al ponerla o cambiarla.
        if (Condicion == CondicionDePago.Credito && fechaAcordada != FechaAcordada)
        {
            var fecha = ValidarFechaAcordada(fechaAcordada, hoy);
            if (!fecha.EsExitoso)
            {
                return fecha;
            }

            FechaAcordada = fechaAcordada;
        }

        Cliente = cliente;
        ClienteId = cliente?.Id;
        CanalVentaId = canalVentaId;
        if (Condicion == CondicionDePago.Contado && formaDeContado is not null)
        {
            foreach (var pago in _pagos)
            {
                pago.CambiarForma(formaDeContado);
            }
        }

        return Resultado.Exito();
    }
}
