using Ivranoq.Application.Ventas;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Ventas.Lista;

// El total es nulo cuando ese día solo tiene ventas anuladas.
public sealed record DiaDeVentas(DateOnly Fecha, string Titulo, string? Total);

public sealed record FilaDeVenta(
    VentaResumen Venta, DiaDeVentas Dia, string Cliente, string Detalle, IReadOnlyList<FotoDeMuestra> Fotos)
{
    public string Hora => FechasEnTexto.Hora(Venta.Fecha);

    public string Lectura => $"{Cliente}, {Detalle}, {FormatoMoneda.Formatear(Venta.Bruto)}, {EnVozAlta(Venta.Estado)}";

    public static string EnVozAlta(EstadoVenta estado) => estado switch
    {
        EstadoVenta.Anulada => "anulada",
        EstadoVenta.ConSaldo => "debe",
        _ => "pagada",
    };
}
