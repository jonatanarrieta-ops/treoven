using Treoven.Application.Ventas;
using Treoven.Desktop.Common;
using Treoven.Desktop.Ventas.Lista;

namespace Treoven.Desktop.Ventas.Clientes;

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
