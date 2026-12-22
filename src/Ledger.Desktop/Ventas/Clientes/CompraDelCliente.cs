using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Desktop.Ventas.Lista;

namespace Ledger.Desktop.Ventas.Clientes;

// Una venta en el historial de un cliente.
public sealed record CompraDelCliente(VentaResumen Venta, string Dia)
{
    public string Titulo => $"N° {Venta.Numero} · {Dia}";

    // Lo que dice un lector de pantalla.
    public string Lectura =>
        $"Venta N° {Venta.Numero}, {Dia}, {Venta.Productos}, {FormatoMoneda.Formatear(Venta.Bruto)}, {FilaDeVenta.EnVozAlta(Venta.Estado)}";

    public static CompraDelCliente De(VentaResumen venta, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(venta);
        return new CompraDelCliente(venta, FechasEnTexto.DiaBreve(DateOnly.FromDateTime(venta.Fecha), hoy));
    }
}
