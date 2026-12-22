using System.Globalization;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Domain.Ventas;

namespace Ledger.Desktop.Ventas.Lista;

// Los datos de una venta como se leen en su detalle.
public sealed class TextosDeVenta(VentaDetalle venta, DateOnly hoy)
{
    public string Titulo { get; } =
        string.IsNullOrWhiteSpace(venta.Contacto) ? $"Venta N° {venta.Numero}" : $"Venta N° {venta.Numero} · {venta.Contacto}";

    public string Comprador { get; } = venta.Cliente ?? FilaDeVenta.SinCliente;

    public string Momento { get; } = $"{FechasEnTexto.Momento(venta.Fecha, hoy)} · {venta.Canal} · "
        + (venta.Condicion == CondicionDePago.Credito ? "a crédito" : "de contado");

    public string MomentoDeAnulacion { get; } =
        venta.FechaAnulacion is { } fecha ? $"Anulada · {FechasEnTexto.Momento(fecha, hoy)}" : string.Empty;

    public string Bruto { get; } = FormatoMoneda.Formatear(venta.Bruto);

    public bool HayComision { get; } = venta.PorcentajeComision > 0;

    public string Comision { get; } = $"Comisión ({venta.PorcentajeComision.ToString("0.##", CultureInfo.CurrentCulture)} %)";

    public string ComisionValor { get; } = FormatoMoneda.Formatear(venta.Comision);

    public string Neto { get; } = FormatoMoneda.Formatear(venta.Neto);

    public int Avance { get; } = Cartera.PorcentajePagado(venta.Bruto, venta.Saldo);

    public string Pagado { get; } = $"Pagado {FormatoMoneda.Formatear(venta.Abonado)}";

    public string Falta { get; } = $"Falta {FormatoMoneda.Formatear(venta.Saldo)}";

    public string Saldar { get; } = $"Saldar {FormatoMoneda.Formatear(venta.Saldo)}";

    public static string PreguntaAlAnular(VentaDetalle venta)
    {
        ArgumentNullException.ThrowIfNull(venta);

        string pregunta =
            $"Los productos de la venta N° {venta.Numero} volverán al inventario y la venta dejará de contar en los totales.";
        decimal abonado = venta.Pagos.Where(p => !p.Anulado).Sum(p => p.Monto);
        return abonado > 0
            ? $"{pregunta}\n\nEl cliente ya había pagado {FormatoMoneda.Formatear(abonado)}: recuerde devolvérselo si corresponde."
            : pregunta;
    }
}
