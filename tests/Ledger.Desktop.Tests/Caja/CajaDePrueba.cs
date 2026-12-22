using System.Globalization;
using Ledger.Application.Caja;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Clientes;
using Ledger.Desktop.Tests.Ventas.Lista;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Tests.Caja;

// El martes 22 de diciembre de la maqueta, a las 5 de la tarde.
internal sealed class CajaDePrueba
{
    public static readonly DateOnly Hoy = new(2026, 12, 22);

    public static readonly DateTime AlAbrir = A(8, 12);

    // Del más reciente al más antiguo, como los entrega el servicio.
    public static readonly IReadOnlyList<HechoDeCaja> Hechos =
    [
        new(A(16, 20), RubroDeCaja.Devoluciones, Money.De(-35_000m), EsAnulacion: true, NumeroDeVenta: 209),
        new(A(16, 5), RubroDeCaja.Entradas, Money.De(30_000m), Detalle: "Sencillo para dar vueltas"),
        new(A(15, 40), RubroDeCaja.Ventas, Money.De(178_000m), NumeroDeVenta: 219),
        new(A(14, 15), RubroDeCaja.Retiros, Money.De(-150_000m), Detalle: "Pago del aseo"),
        new(A(12, 30), RubroDeCaja.Ventas, Money.De(62_000m), NumeroDeVenta: 217),
        new(A(11, 45), RubroDeCaja.Gastos, Money.De(-18_000m), Detalle: "Bolsas impresas"),
        new(A(11, 10), RubroDeCaja.Abonos, Money.De(50_000m), NumeroDeVenta: 203, Detalle: "Carolina Ríos"),
        new(A(10, 20), RubroDeCaja.Ventas, Money.De(124_000m), NumeroDeVenta: 215, Detalle: "Luis Herrera"),
        new(A(9, 5), RubroDeCaja.Ventas, Money.De(89_000m), NumeroDeVenta: 214),
    ];

    public static readonly HistorialDeCaja UltimosDias = new(
        [
            Cerrada(21, 512_000m, 512_000m),
            Cerrada(19, 566_000m, 561_000m, "Di vueltas de más a un cliente"),
            Cerrada(18, 437_000m, 439_000m, "Un cliente no recibió las vueltas"),
            Cerrada(16, 438_000m, 438_000m),
            Cerrada(15, 300_000m, 300_000m),
        ],
        [new DiaSinCaja(Hoy.AddDays(-5), 214_000m, 3)]);

    public CajaDePrueba(EstadoDeCaja? estado = null)
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        Servicio = new CajaFalsa { Estado = estado ?? SinAbrir(), Historial = UltimosDias };
        ViewModel = new CajaViewModel(Servicio, Ventanas, Dialogos, Navegador, Reloj);
    }

    public CajaFalsa Servicio { get; }

    public VentanasDeCajaFalsas Ventanas { get; } = new();

    public DialogosFalsos Dialogos { get; } = new();

    public NavegadorFalso Navegador { get; } = new();

    public RelojFijo Reloj { get; } = new(new DateTimeOffset(2026, 12, 22, 17, 0, 0, TimeSpan.FromHours(-5)));

    public CajaViewModel ViewModel { get; }

    public static DateTime A(int hora, int minuto) => new(2026, 12, 22, hora, minuto, 0);

    public static EstadoDeCaja SinAbrir(params HechoDeCaja[] hechos) =>
        new(Hoy, null, null, hechos, [], 100_000m, HayVentasHoy: hechos.Length > 0);

    public static EstadoDeCaja SinCerrar() => SinAbrir() with { SinCerrar = Dia(21, 512_000m) };

    public static EstadoDeCaja Abierta(IReadOnlyList<HechoDeCaja>? hechos = null, decimal baseInicial = 100_000m)
    {
        hechos ??= Hechos;
        return new EstadoDeCaja(
            Hoy,
            new DiaDeCaja(Guid.CreateVersion7(), Hoy, AlAbrir, null, null, null, CuentaDeCaja.De(Money.De(baseInicial), hechos), null),
            null,
            hechos,
            [new("Transferencia", 240_000m), new("Nequi", 156_000m), new("Daviplata", 62_000m)],
            baseInicial,
            HayVentasHoy: true);
    }

    public static EstadoDeCaja CerradaHoy(
        decimal contado = 428_000m, string? nota = "Di vueltas de más en la mañana", params HechoDeCaja[] despues)
    {
        var abierta = Abierta();
        CuentaDeCaja? corregida = despues.Length == 0 ? null : CuentaDeCaja.De(Money.De(100_000m), [.. despues, .. Hechos]);
        return abierta with
        {
            DeHoy = abierta.DeHoy! with { Cerrada = A(19, 15), Contado = contado, Nota = nota, CuentaCorregida = corregida },
            Hechos = [.. despues, .. Hechos],
        };
    }

    public static DiaDeCaja Dia(int dia, decimal esperado, decimal baseInicial = 100_000m) => new(
        Guid.CreateVersion7(),
        new DateOnly(2026, 12, dia),
        new DateTime(2026, 12, dia, 8, 0, 0),
        null,
        null,
        null,
        CuentaDeCaja.De(
            Money.De(baseInicial),
            [new HechoDeCaja(new DateTime(2026, 12, dia, 9, 0, 0), RubroDeCaja.Ventas, Money.De(esperado - baseInicial), NumeroDeVenta: 1)]),
        null);

    public static DiaDeCaja Cerrada(int dia, decimal esperado, decimal contado, string? nota = null) =>
        Dia(dia, esperado) with { Cerrada = new DateTime(2026, 12, dia, 19, 0, 0), Contado = contado, Nota = nota };
}
