using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;

namespace Ledger.Domain.Ventas;

// Cambios después de vender. Los productos y el total no se editan: si hubo un error se anula y se vende de nuevo.
public sealed partial class Venta
{
    // RF-CON-05 y 06: devuelve el stock. Sus pagos dejan de contar porque la venta queda anulada.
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

    // RF-CON-07: nula = sin comisión. No cambia lo que debe el cliente.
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

    // RF-CON-04: solo datos que no cambian montos ni inventario.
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

        // Una fecha ya vencida se conserva: solo se exige que no sea pasada al ponerla o cambiarla.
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
