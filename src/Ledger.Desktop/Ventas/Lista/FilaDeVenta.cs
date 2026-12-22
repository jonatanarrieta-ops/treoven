using Ledger.Application.Ventas;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ventas.Lista;

// Total nulo: ese día solo tiene ventas anuladas.
public sealed record DiaDeVentas(DateOnly Fecha, string Titulo, string? Total);

public sealed record FotoDeVenta(string Nombre, string? RutaMiniatura)
{
    // Es lo que lee un lector de pantalla.
    public override string ToString() => Nombre;
}

public sealed record FilaDeVenta(
    VentaResumen Venta, DiaDeVentas Dia, string Cliente, string Detalle, IReadOnlyList<FotoDeVenta> Fotos)
{
    public const string SinCliente = "Cliente de mostrador";

    public string Hora => FechasEnTexto.Hora(Venta.Fecha);

    // Lo que dice un lector de pantalla al recorrer la lista.
    public string Lectura => $"{Cliente}, {Detalle}, {FormatoMoneda.Formatear(Venta.Bruto)}, {EnVozAlta(Venta.Estado)}";

    public static string EnVozAlta(EstadoVenta estado) => estado switch
    {
        EstadoVenta.Anulada => "anulada",
        EstadoVenta.ConSaldo => "debe",
        _ => "pagada",
    };
}
