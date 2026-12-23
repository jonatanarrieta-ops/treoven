using System.Globalization;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Gastos;
using Ledger.Desktop.Inicio;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Clientes;
using Ledger.Desktop.Tests.Ventas.Lista;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;
using Microsoft.Extensions.Logging.Abstractions;
using static Ledger.Desktop.Tests.Caja.CajaDePrueba;
using static Ledger.Desktop.Tests.Caja.PantallaDeCaja;
using static Ledger.Desktop.Tests.Dobles.TextosDibujados;

namespace Ledger.Desktop.Tests.Inicio;

// La celda "En caja ahora", dibujada de verdad.
[Collection(nameof(AplicacionDePrueba))]
public sealed class CajaEnInicioPageTests(AplicacionDePrueba aplicacion)
{
    // Lo que le queda a la página en ventanas de 1100 x 700 y 900 x 600, que son las que se prometen.
    private static readonly Size Grande = new(1018, 662);
    private static readonly Size Chica = new(818, 562);

    private readonly CajaFalsa _caja = new() { Estado = Abierta() };
    private readonly NavegadorFalso _navegador = new();
    private readonly RelojFijo _reloj = new(new DateTimeOffset(Hoy.ToDateTime(new TimeOnly(15, 0)), TimeSpan.FromHours(-5)));

    // El miércoles 30 de septiembre es de lo más largo que puede decir una caja sin cerrar.
    public static TheoryData<bool, string, string> Casos => new()
    {
        { false, "$ 12.500.000", "Abierta desde las 12:12 p.\u00a0m." },
        { true, "$ 12.500.000", "Abierta desde las 12:12 p.\u00a0m." },
        { false, "$ 12.500.000", "Cerrada a las 12:15 p.\u00a0m." },
        { true, "$ 12.500.000", "Cerrada a las 12:15 p.\u00a0m." },
        { false, "Sin abrir", "Abrir la caja" },
        { true, "Sin abrir", "Abrir la caja" },
        { false, "Sin cerrar", "La del miércoles 30 de septiembre" },
        { true, "Sin cerrar", "La del miércoles 30 de septiembre" },
        { false, "Sin datos", "No se pudo leer la caja" },
        { true, "Sin datos", "No se pudo leer la caja" },
    };

    [Theory]
    [MemberData(nameof(Casos))]
    public void CadaCaso_SeVeCompleto(bool enChica, string cifra, string detalle)
    {
        var abierta = Abierta([], 12_500_000m);
        var deHoy = abierta.DeHoy! with { Abierta = A(12, 12) };
        _caja.Estado = detalle[..7] switch
        {
            "Abierta" => abierta with { DeHoy = deHoy },
            "Cerrada" => abierta with { DeHoy = deHoy with { Cerrada = A(12, 15), Contado = 12_500_000m } },
            "Abrir l" => SinAbrir(),
            _ => SinAbrir() with { SinCerrar = Dia(1, 12_500_000m) with { Dia = new DateOnly(2026, 9, 30) } },
        };
        _caja.ErrorAlLeer = cifra == "Sin datos" ? new InvalidOperationException("base dañada") : null;

        ConLaPagina(enChica ? Chica : Grande, (marco, _) =>
            EstanCompletos(Con<Button>(marco, "EnCaja"), "En caja ahora", cifra, detalle));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConOtraVentaDespuesDeCerrar_SeVeCompleto(bool enChica)
    {
        _caja.Estado = CerradaHoy(
            12_438_000m, despues: new HechoDeCaja(A(19, 40), RubroDeCaja.Ventas, Money.De(62_000m), NumeroDeVenta: 220));

        ConLaPagina(enChica ? Chica : Grande, (marco, _) =>
            EstanCompletos(Con<Button>(marco, "EnCaja"), "En caja ahora", "$ 12.500.000", "Cambió después de cerrar"));
    }

    [Fact]
    public void ConElTeclado_LlevaACaja() => ConLaPagina(Grande, (marco, _) =>
    {
        var celda = Con<Button>(marco, "EnCaja");
        celda.Focus().ShouldBeTrue();
        UIElementAutomationPeer.CreatePeerForElement(celda).GetName()
            .ShouldBe("En caja ahora: $ 430.000. Abierta desde las 8:12 a.\u00a0m.");

        Presionar(Key.Enter);

        _navegador.Pagina.ShouldBe(typeof(CajaPage));
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SuMarcoDeFoco_SeVeCompleto(bool enChica) => ConLaPagina(enChica ? Chica : Grande, (marco, _) =>
        MarcoDeFoco.EstaCompleto(Con<Button>(marco, "EnCaja"), marco));

    [Fact]
    public void AlReactivarLaVentanaOtroDia_YaNoMuestraLaCajaDeAyer() => ConLaPagina(Grande, (marco, _) =>
    {
        EstanCompletos(Con<Button>(marco, "EnCaja"), "$ 430.000", "Abierta desde las 8:12 a.\u00a0m.");
        _reloj.Ahora = _reloj.Ahora.AddDays(1);
        _caja.Estado = SinAbrir() with { Hoy = Hoy.AddDays(1), SinCerrar = _caja.Estado.DeHoy };

        Reactivar(Window.GetWindow(marco));

        EstanCompletos(Con<Button>(marco, "EnCaja"), "Sin cerrar", "La del martes 22");
    });

    [Fact]
    public void AlReactivarLaVentanaElMismoDia_NoVuelveALeer() => ConLaPagina(Grande, (marco, _) =>
    {
        Reactivar(Window.GetWindow(marco));

        _caja.Lecturas.ShouldBe(1);
    });

    // La ventana vive más que la página: una que ya no se ve no debe seguir leyendo.
    [Fact]
    public void AlSalirDeLaPagina_YaNoEscuchaALaVentana() => ConLaPagina(Grande, (marco, _) =>
    {
        marco.Navigate(new Page());
        AplicacionDePrueba.Esperar();
        _reloj.Ahora = _reloj.Ahora.AddDays(1);

        Reactivar(Window.GetWindow(marco));

        _caja.Lecturas.ShouldBe(1);
    });

    private void ConLaPagina(Size tamano, Action<Frame, InicioViewModel> prueba) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var configuracion = new ConfiguracionFalsa();
        configuracion.Identidad = configuracion.Identidad with { NombreNegocio = "Variedades y Confecciones La Esquina del Centro" };
        var vm = new InicioViewModel(
            new InicioFalso(), _caja, configuracion, new ImagenesFalsas(), _navegador, new GastoPorRegistrar(),
            _reloj, NullLogger<InicioViewModel>.Instance);
        var marco = new Frame
        {
            NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden,
            Width = tamano.Width,
            Height = tamano.Height,
        };
        var ventana = new Window { Content = marco, Width = tamano.Width + 40, Height = tamano.Height + 60 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            marco.Navigate(new InicioPage(vm));
            AplicacionDePrueba.Esperar();
            prueba(marco, vm);
        }
        finally
        {
            ventana.Close();
        }
    });
}
