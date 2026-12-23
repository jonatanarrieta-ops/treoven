using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Navigation;
using Ledger.Application.Caja;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Common;
using Ledger.Desktop.Shell;
using Ledger.Desktop.Tests.Dobles;
using Microsoft.Extensions.Logging.Abstractions;
using static Ledger.Desktop.Tests.Caja.CajaDePrueba;
using static Ledger.Desktop.Tests.Caja.DiasDePrueba;
using static Ledger.Desktop.Tests.Caja.PantallaDeCaja;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Dobles.TextosDibujados;

namespace Ledger.Desktop.Tests.Caja;

// 818 x 562 y 1018 x 662: lo que le queda a la página en ventanas de 900 x 600 y de 1100 x 700.
[Collection(nameof(AplicacionDePrueba))]
public sealed class DiasDeCajaPageTests(AplicacionDePrueba aplicacion)
{
    private const decimal Millones = 12_500_000m;

    private static readonly string NotaLarga = string.Join(' ', Enumerable.Repeat("vueltas", 25));

    [Fact]
    public void EnElRiel_CajaSigueMarcada()
    {
        var menu = new MainWindowViewModel(
            new MarcaDelNegocio(new ConfiguracionFalsa(), new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance));

        menu.IrA(typeof(DiasDeCajaPage));

        menu.PaginaActual.ShouldBe(typeof(DiasDeCajaPage));
        menu.Opciones.Where(o => o.EsActual).ShouldHaveSingleItem().Texto.ShouldBe("Caja");
    }

    [Theory]
    [InlineData("SinCerrar")]
    [InlineData("SinAbrir")]
    [InlineData("Abierta")]
    [InlineData("Cerrada")]
    public void DesdeCaja_SeLlegaEnCualquieraDeSusVistas(string vista) => Abrir(
        aplicacion,
        vista switch { "SinCerrar" => SinCerrar(), "SinAbrir" => SinAbrir(), "Abierta" => Abierta(), _ => CerradaHoy() },
        (marco, caja) =>
        {
            caja.ViewModel.Vista.ToString().ShouldBe(vista);
            EstanCompletos(marco, "Días anteriores");
            Boton(marco, "Días anteriores").Focus().ShouldBeTrue();
            Presionar(Key.Enter);
            caja.Navegador.Pagina.ShouldBe(typeof(DiasDeCajaPage));
        },
        818,
        562);

    [Fact]
    public void CuatrocientosDias_SoloDibujaLosQueSeVen() => ConLaPagina(CuatrocientosDias(), (marco, dias) =>
    {
        dias.ViewModel.Dias.Count.ShouldBe(400);
        Descendientes<ListBoxItem>(Lista(marco)).Count().ShouldBeInRange(5, 40);
        VirtualizingPanel.GetVirtualizationMode(Lista(marco)).ShouldBe(VirtualizationMode.Recycling);
    });

    [Theory]
    [InlineData(818, 562)]
    [InlineData(1018, 662)]
    public void ConMillones_NoCortaNingunaCifra(double ancho, double alto) => ConLaPagina(
        new(
            [
                Completa(21, Millones, -Millones, NotaLarga) with { CuentaCorregida = Dia(21, Millones).Cuenta },
                Dia(20, Millones),
                Completa(19, Millones, Millones, NotaLarga),
            ],
            [new DiaSinCaja(new DateOnly(2026, 12, 18), Millones, 3)]),
        (marco, dias) =>
        {
            EstanCompletos(
                Lista(marco), "Diciembre", "2 no cuadraron", "Debía haber $ 12.500.000", "Efectivo del día $ 12.500.000",
                "Faltaron $ 12.500.000", "Sobraron $ 12.500.000", "Sin cerrar", "Sin caja");
            var panel = Panel(marco);
            EstanCompletos(panel, "Faltaron $ 12.500.000", "+$ 37.500.000", "Debía haber", "$ 37.500.000", "Contó", "$ 25.000.000");
            foreach (var texto in Descendientes<TextBlock>(panel).Where(t => t.IsVisible && t.TextWrapping == TextWrapping.Wrap && t.Text.Length > 0))
            {
                SeLeeEntero(panel, texto);
            }

            dias.Elegir(18);
            AplicacionDePrueba.Esperar();
            SeLeeEntero(panel, Descendientes<TextBlock>(panel).Single(t => t.IsVisible && t.Text.StartsWith("Hubo 3", StringComparison.Ordinal)));
        },
        ancho,
        alto);

    // Lo de un día sin caja no se confunde con una cuenta en cero.
    [Fact]
    public void DiaSinCaja_NoMuestraCuenta() => ConLaPagina(DeLaMaqueta, (marco, dias) =>
    {
        Textos(Panel(marco)).ShouldContain("Debía haber");
        Textos(Panel(marco)).ShouldNotContain("Nota: ");

        dias.Elegir(17);
        AplicacionDePrueba.Esperar();

        Textos(Panel(marco)).ShouldBe(
        [
            "Sin caja", "Jueves 17 de diciembre", "No se abrió la caja",
            "Hubo 3 pagos en efectivo por $\u00a0214.000. Como no se abrió la caja, no hay cuenta para comparar.",
        ]);
    });

    [Fact]
    public void SinCerrar_NoOfreceNadaMasQueSuCuenta() => ConLaPagina(new([Dia(21, 512_000m)], []), (marco, _) =>
    {
        Textos(Panel(marco)).ShouldContain("Debía haber");
        Textos(Panel(marco)).ShouldNotContain("Contó");
        Descendientes<Button>(Panel(marco)).Where(b => b.IsVisible).ShouldBeEmpty();
    });

    [Theory]
    [InlineData(818, 562)]
    [InlineData(1018, 662)]
    public void Lista_UnaSolaParadaDeTab_YLasFlechasCambianElPanel(double ancho, double alto) => ConLaPagina(
        DosMeses(),
        (marco, dias) =>
        {
            dias.Elegir(16);
            AplicacionDePrueba.Esperar();
            Descendientes<ComboBox>(marco).Single().Focus().ShouldBeTrue();

            Presionar(Key.Tab);
            var fila = Keyboard.FocusedElement.ShouldBeOfType<ListBoxItem>();
            fila.DataContext.ShouldBe(dias.ViewModel.Elegido);
            MarcoDeFoco.EstaCompleto(fila, marco);

            // El título de noviembre no es una parada.
            Presionar(Key.Down);
            Keyboard.FocusedElement.ShouldBeOfType<ListBoxItem>().DataContext.ShouldBe(dias.ViewModel.Elegido);
            Textos(Panel(marco)).ShouldContain("Lunes 30 de noviembre");
            Presionar(Key.Up);
            Textos(Panel(marco)).ShouldContain("Miércoles 16 de diciembre");

            Presionar(Key.Tab);
            Lista(marco).IsKeyboardFocusWithin.ShouldBeFalse();
            Descendientes<ListBoxItem>(Lista(marco)).ShouldAllBe(
                f => AutomationProperties.GetName(f) == ((FilaDeDia)f.DataContext).Lectura);
        },
        ancho,
        alto);

    // La lista no dibuja las filas que no se ven: las flechas tienen que seguir más allá.
    [Fact]
    public void LasFlechas_SiguenMasAllaDeLoQueSeVe() => ConLaPagina(CuatrocientosDias(), (marco, dias) =>
    {
        ((UIElement)Lista(marco).ItemContainerGenerator.ContainerFromItem(dias.ViewModel.Dias[0])).Focus().ShouldBeTrue();
        for (int i = 0; i < 40; i++)
        {
            Presionar(Key.Down);
        }

        dias.ViewModel.Elegido.ShouldBe(dias.ViewModel.Dias[40]);
        Keyboard.FocusedElement.ShouldBeOfType<ListBoxItem>().DataContext.ShouldBe(dias.ViewModel.Dias[40]);
    });

    // El botón que trajo hasta aquí se fue con la página de antes.
    [Fact]
    public void AlEntrarConElTeclado_ElFocoVaAlDiaElegido() => ConLaPagina(DeLaMaqueta, (_, dias) =>
        Keyboard.FocusedElement.ShouldBeOfType<ListBoxItem>().DataContext.ShouldBe(dias.ViewModel.Dias[0]));

    [Fact]
    public void AlCambiarElPeriodo_ElElegidoSigueALaVista_YElFocoEnElPeriodo() => ConLaPagina(CuatrocientosDias(), (marco, dias) =>
    {
        dias.ViewModel.Elegido = dias.ViewModel.Dias[200];
        AplicacionDePrueba.Esperar();
        var periodo = Descendientes<ComboBox>(marco).Single();
        periodo.Focus().ShouldBeTrue();

        periodo.SelectedItem = Periodos.Opciones.Single(o => o.Periodo == Periodo.Todo);
        AplicacionDePrueba.Esperar();

        dias.Servicio.Historiales[^1].ShouldBe((null, null));
        dias.ViewModel.Elegido.ShouldBe(dias.ViewModel.Dias[200]);
        var fila = (FrameworkElement)Lista(marco).ItemContainerGenerator.ContainerFromItem(dias.ViewModel.Elegido);
        fila.ShouldNotBeNull();
        const double Redondeo = 0.5;
        fila.TranslatePoint(default, Lista(marco)).Y
            .ShouldBeInRange(-Redondeo, Lista(marco).ActualHeight - fila.ActualHeight + Redondeo);
        periodo.IsKeyboardFocusWithin.ShouldBeTrue();
    });

    // Lo que no cabe se alcanza con el teclado, y el día siguiente se lee desde el principio.
    [Fact]
    public void Panel_SiNoCabe_SeDeslizaYCadaDiaEmpiezaArriba() => ConLaPagina(
        new(
            [
                Completa(21, Millones, -Millones, NotaLarga) with { CuentaCorregida = Dia(21, Millones).Cuenta },
                Completa(19, Millones, Millones, NotaLarga) with { CuentaCorregida = Dia(19, Millones).Cuenta },
            ],
            []),
        (marco, dias) =>
        {
            var zona = Con<ScrollViewer>(Panel(marco), "Zona");
            zona.Focus().ShouldBeTrue();
            Presionar(Key.PageDown);
            zona.VerticalOffset.ShouldBeGreaterThan(0);

            dias.Elegir(19);
            AplicacionDePrueba.Esperar();
            zona.VerticalOffset.ShouldBe(0);
        },
        818,
        480);

    [Fact]
    public void SinDias_SoloExplicaPorQue() => ConLaPagina(new([], []), (marco, dias) =>
    {
        EstanCompletos(marco, "Días anteriores", "‹ Volver a la caja de hoy");
        SeLeeEntero(marco, Descendientes<TextBlock>(marco).Single(t => t.IsVisible && t.Text == dias.ViewModel.PorQueNoHay));
        (Lista(marco).IsVisible, Panel(marco).IsVisible).ShouldBe((false, false));
        Descendientes<ComboBox>(marco).Single().IsVisible.ShouldBeTrue();
    });

    [Theory]
    [InlineData(818, 562)]
    [InlineData(1018, 662)]
    public void ElegirFechas_NoTapaElTitulo(double ancho, double alto) => ConLaPagina(
        DeLaMaqueta,
        (marco, dias) =>
        {
            dias.ViewModel.Fechas.Seleccionado = Periodos.Opciones.Single(o => o.Periodo == Periodo.Rango);
            AplicacionDePrueba.Esperar();
            EstanCompletos(marco, "Días anteriores", "‹ Volver a la caja de hoy", "Desde", "Hasta");
            Lista(marco).ActualHeight.ShouldBeGreaterThan(300);
        },
        ancho,
        alto);

    [Fact]
    public void AlReactivarLaVentanaOtroDia_ApareceLaDeAyer_YElFocoSigueEnElElegido() => ConLaPagina(
        new([Abierta().DeHoy!, .. DeLaMaqueta.Dias], []),
        (marco, dias) =>
        {
            dias.Elegir(18);
            AplicacionDePrueba.Esperar();
            ((UIElement)Lista(marco).ItemContainerGenerator.ContainerFromItem(dias.ViewModel.Elegido)).Focus().ShouldBeTrue();
            dias.Reloj.Ahora = dias.Reloj.Ahora.AddDays(1);

            Reactivar(Window.GetWindow(marco));

            dias.ViewModel.Dias[0].Dia.ShouldBe(Hoy);
            var fila = Keyboard.FocusedElement.ShouldBeOfType<ListBoxItem>();
            fila.DataContext.ShouldBe(dias.ViewModel.Elegido);
            ((FilaDeDia)fila.DataContext).Dia.Day.ShouldBe(18);
        });

    [Fact]
    public void AlSalirDeLaPagina_YaNoEscuchaALaVentana() => ConLaPagina(DeLaMaqueta, (marco, dias) =>
    {
        marco.Navigate(new Page());
        AplicacionDePrueba.Esperar();
        dias.Reloj.Ahora = dias.Reloj.Ahora.AddDays(1);

        Reactivar(Window.GetWindow(marco));

        dias.Servicio.Historiales.Count.ShouldBe(1);
    });

    [Fact]
    public void LosLectoresDePantalla_NoOyenDatosInternos() => ConLaPagina(DeLaMaqueta, (marco, _) =>
        LectorDePantalla.Leer(Window.GetWindow(marco), "Marco").ShouldAllBe(e => !e.Nombre.Contains('{') && !e.Nombre.Contains("Ledger.")));

    private static HistorialDeCaja DosMeses() => new(
        [.. DeLaMaqueta.Dias, El(new DateOnly(2026, 11, 30), Cerrada(1, 100_000m, 100_000m))], DeLaMaqueta.SinCaja);

    private static HistorialDeCaja CuatrocientosDias() =>
        new([.. Enumerable.Range(1, 400).Select(i => El(Hoy.AddDays(-i), Cerrada(1, 200_000m, 200_000m)))], []);

    private static PanelDelDia Panel(DependencyObject raiz) => Descendientes<PanelDelDia>(raiz).Single();

    private static List<string> Textos(DependencyObject raiz) =>
        [.. Descendientes<TextBlock>(raiz).Where(t => t.IsVisible && t.Text.Length > 0).Select(t => t.Text)];

    private void ConLaPagina(
        HistorialDeCaja historial, Action<Frame, DiasDePrueba> prueba, double ancho = 1018, double alto = 662) =>
        aplicacion.Ejecutar(() =>
        {
            var dias = new DiasDePrueba(historial);
            var marco = new Frame
            {
                Name = "Marco", NavigationUIVisibility = NavigationUIVisibility.Hidden, Width = ancho, Height = alto,
            };
            var ventana = new Window { Content = marco, Width = ancho + 40, Height = alto + 60 };
            AplicacionDePrueba.Mostrar(ventana);
            try
            {
                marco.Navigate(new DiasDeCajaPage(dias.ViewModel) { Language = XmlLanguage.GetLanguage("es-CO") });
                AplicacionDePrueba.Esperar();
                prueba(marco, dias);
            }
            finally
            {
                ventana.Close();
            }
        });
}
