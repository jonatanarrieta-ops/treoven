using Ivranoq.Application.Ventas;
using Ivranoq.Desktop.Common;
using Ivranoq.Desktop.Ventas.Lista;

namespace Ivranoq.Desktop.Ventas.Clientes;

public sealed record CompraDelCliente(VentaResumen Venta, string Dia)
{
    public string Titulo => $"N° {Venta.Numero} · {Dia}";

    public string Lectura =>
        $"Venta N° {Venta.Numero}, {Dia}, {Venta.Productos}, {FormatoMoneda.Formatear(Venta.Bruto)}, {FilaDeVenta.EnVozAlta(Venta.Estado)}";

    public static CompraDelCliente De(VentaResumen venta, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(venta);
        return new CompraDelCliente(venta, FechasEnTexto.DiaBreve(DateOnly.FromDateTime(venta.Fecha), hoy));
    }
}
