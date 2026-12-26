using Treoven.Application.Ventas;
using Treoven.Desktop.Common;

namespace Treoven.Desktop.Ventas.Vender;

public sealed record VentaCobrada(int Numero, string Total, string ComoPago)
{
    public string Titulo => $"Venta N° {Numero} cobrada";

    public string Anuncio => $"{Titulo}: {Total}. {ComoPago}.";

    // Sale de lo que se guardó y no de la pantalla, que ya pudo cambiar.
    public static VentaCobrada De(int numero, NuevaVenta venta, string? metodo)
    {
        ArgumentNullException.ThrowIfNull(venta);

        decimal total = venta.Lineas.Sum(l => l.Cantidad * l.PrecioUnitario);
        return new(
            numero,
            FormatoMoneda.Formatear(total),
            venta.EsCredito ? FormatoMoneda.SinPartir(ACredito(total, venta.AbonoInicial))
            : metodo is null ? "De contado"
            : $"De contado, {FormaDePagoEnTexto.ConQue(metodo)}");
    }

    private static string ACredito(decimal total, decimal abono)
    {
        string debe = $"debe {FormatoMoneda.Formatear(total - abono)}";
        return abono == 0m ? $"A crédito: {debe}"
            : abono == total ? $"A crédito: pagó {FormatoMoneda.Formatear(abono)}"
            : $"A crédito: abonó {FormatoMoneda.Formatear(abono)} y {debe}";
    }
}
