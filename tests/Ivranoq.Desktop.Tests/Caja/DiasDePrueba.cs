using System.Globalization;
using Ivranoq.Application.Caja;
using Ivranoq.Desktop.Caja;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Desktop.Tests.Ventas.Clientes;
using Ivranoq.Desktop.Tests.Ventas.Lista;
using Ivranoq.Domain.Caja;
using Ivranoq.Domain.Common;
using static Ivranoq.Desktop.Tests.Caja.CajaDePrueba;

namespace Ivranoq.Desktop.Tests.Caja;

internal sealed class DiasDePrueba
{
    public static readonly HistorialDeCaja DeLaMaqueta = new(
        [
            Cerrada(21, 512_000m, 512_000m),
            Cerrada(19, 566_000m, 561_000m, "Di vueltas de más a un cliente"),
            Cerrada(18, 437_000m, 439_000m, "Un cliente no recibió las vueltas"),
            Cerrada(16, 438_000m, 438_000m),
        ],
        [new DiaSinCaja(Hoy.AddDays(-5), 214_000m, 3)]);

    public DiasDePrueba(HistorialDeCaja? historial = null)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        Servicio = new CajaFalsa { Estado = SinAbrir(), Historial = historial ?? DeLaMaqueta };
        ViewModel = new DiasDeCajaViewModel(Servicio, Navegador, Pdf.Cierre(Dialogos), Reloj);
    }

    public CajaFalsa Servicio { get; }

    public DialogosFalsos Dialogos { get; } = new();

    public PdfFalso Pdf { get; } = new();

    public NavegadorFalso Navegador { get; } = new();

    public RelojFijo Reloj { get; } = new(new DateTimeOffset(2026, 12, 22, 17, 0, 0, TimeSpan.FromHours(-5)));

    public DiasDeCajaViewModel ViewModel { get; }

    public static async Task<DiasDePrueba> CargarAsync(HistorialDeCaja? historial = null)
    {
        var dias = new DiasDePrueba(historial);
        await dias.ViewModel.CargarAsync();
        return dias;
    }

    public void Elegir(DateOnly dia) => ViewModel.Elegido = ViewModel.Dias.Single(d => d.Dia == dia);

    public void Elegir(int dia) => Elegir(new DateOnly(2026, 12, dia));

    public static DiaDeCaja Completa(int dia, decimal cadaUno, decimal diferencia, string? nota = null)
    {
        var valor = Money.De(cadaUno);
        var menos = Money.De(-cadaUno);
        var cuenta = new CuentaDeCaja(valor, valor + valor + valor, valor, menos, valor, menos, menos);
        return Cerrada(dia, 0m, cuenta.Esperado.Valor + diferencia, nota) with { Cuenta = cuenta };
    }

    public static DiaDeCaja El(DateOnly dia, DiaDeCaja caja) => caja with
    {
        Dia = dia,
        Abierta = dia.ToDateTime(new TimeOnly(8, 5)),
        Cerrada = caja.Cerrada is null ? null : dia.ToDateTime(new TimeOnly(19, 10)),
    };
}
