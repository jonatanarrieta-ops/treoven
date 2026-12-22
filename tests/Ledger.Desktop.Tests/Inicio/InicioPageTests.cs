using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Ledger.Desktop.Common;
using Ledger.Desktop.Gastos;
using Ledger.Desktop.Inicio;
using Ledger.Desktop.Productos;
using Ledger.Desktop.Tests.Caja;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Clientes;
using Ledger.Desktop.Tests.Ventas.Lista;
using Ledger.Desktop.Ventas.Vender;
using Microsoft.Extensions.Logging.Abstractions;
using Wpf.Ui.Controls;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Inicio.InicioFalso;
using static Ledger.Desktop.Tests.Ventas.Clientes.PantallaDeClientes;

namespace Ledger.Desktop.Tests.Inicio;

[Collection(nameof(AplicacionDePrueba))]
public sealed class InicioPageTests(AplicacionDePrueba aplicacion)
{
    // Lo que le queda a la página en ventanas de 1100 x 700 y 900 x 600, que son las que se prometen.
    private static readonly Size Grande = new(1018, 662);
    private static readonly Size Chica = new(818, 562);

    private static readonly double[] AltosDeLaPagina = [662, 900, 662];
    private static readonly string[] Paneles = ["PanelDeVentas", "PanelPorReponer"];

    private readonly InicioFalso _inicio = new();
    private readonly CajaFalsa _caja = new() { Estado = CajaDePrueba.SinAbrir() };
    private readonly NavegadorFalso _navegador = new();

    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 1)]
    [InlineData(false, -1)]
    [InlineData(true, -1)]
    public void LasCifrasEnormes_SeVenCompletas(bool enChica, int signo)
    {
        const decimal enorme = 125_250_000m;
        _inicio.Resumen = _inicio.Resumen with
        {
            VendidoHoy = enorme, GananciaDelMes = signo * enorme, GananciaDelMesAnterior = -enorme, PorCobrar = enorme,
        };

        ConLaPagina(enChica ? Chica : Grande, (marco, _) =>
        {
            var cifras = Descendientes<UniformGrid>(marco).Single(u => u.Name == "Cifras");

            cifras.Columns.ShouldBe(enChica ? 2 : 4);
            SeVeCompleto(cifras, "$ 125.250.000");
            SeVeCompleto(cifras, signo < 0 ? "−$ 125.250.000" : "$ 125.250.000");
            SeVeCompleto(cifras, "Noviembre completo: −$ 125.250.000");
            NadaSeSale(cifras);
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CabeEnteraSinDeslizar(bool enChica) => ConLaPagina(enChica ? Chica : Grande, (marco, _) =>
    {
        Descendientes<ScrollViewer>(marco).First().ScrollableHeight.ShouldBe(0);
        NadaSeSale(marco);
    });

    // Crecen con la ventana y vuelven a encogerse con ella; el gráfico, nunca por debajo de lo que se lee bien.
    [Fact]
    public void LosDosPaneles_LleganHastaAbajo() => ConLaPagina(Grande, (marco, _) =>
    {
        foreach (double alto in AltosDeLaPagina)
        {
            marco.Height = alto;
            AplicacionDePrueba.Esperar();

            Descendientes<ScrollViewer>(marco).First().ScrollableHeight.ShouldBe(0);
            foreach (string panel in Paneles)
            {
                var borde = Descendientes<Border>(marco).Single(b => b.Name == panel);
                borde.TranslatePoint(new Point(0, borde.ActualHeight), marco).Y.ShouldBe(alto - 12, 1);
            }

            var barras = Descendientes<AreaDeBarra>(marco).ToList();
            barras.Max(b => ((Border)b.Child).ActualHeight).ShouldBe(barras[0].ActualHeight);
            barras[0].ActualHeight.ShouldBeGreaterThan(alto - 420);
        }

        marco.Height = 300;
        AplicacionDePrueba.Esperar();
        Descendientes<ScrollViewer>(marco).First().ScrollableHeight.ShouldBeGreaterThan(0);
        Descendientes<AreaDeBarra>(marco).First().ActualHeight.ShouldBeGreaterThanOrEqualTo(176);
    });

    // Con el color de los enlaces parecía uno.
    [Fact]
    public void ElPeriodoDelGrafico_NoPareceUnEnlace() => ConLaPagina(Grande, (marco, _) =>
        ColorDe(marco, "Periodo").ShouldBe(ColorDelTema("TextFillColorSecondaryBrush")));

    [Fact]
    public void ConElTeclado_SeRecorreElGraficoYSeVeCadaMonto() => ConLaPagina(Grande, (marco, vm) =>
    {
        Botones(marco).Single(b => Equals(b.Content, "Nueva venta")).Focus().ShouldBeTrue();

        PasarAlSiguiente();
        ((FrameworkElement)Keyboard.FocusedElement).Name.ShouldBe("EnCaja");
        PasarAlSiguiente();
        BarraEnfocada().ShouldBe(vm.Barras[0]);
        Oprimir(Key.Left);
        BarraEnfocada().ShouldBe(vm.Barras[0]);
        Oprimir(Key.Right);
        Oprimir(Key.Right);
        BarraEnfocada().ShouldBe(vm.Barras[2]);
        Oprimir(Key.Left);
        BarraEnfocada().ShouldBe(vm.Barras[1]);

        var barra = (FrameworkElement)Keyboard.FocusedElement;
        barra.FocusVisualStyle.ShouldNotBeNull();
        barra.ToolTip.ShouldBe(vm.Barras[1].Lectura);
        ToolTipService.GetShowsToolTipOnKeyboardFocus(barra).ShouldBe(true);

        // Una sola parada: el siguiente Tab ya sale del gráfico.
        PasarAlSiguiente();
        ((ContentControl)Keyboard.FocusedElement).Content.ShouldBe("6 productos");
    });

    [Fact]
    public void LaPerdidaYLosVencidos_VanEnRojo()
    {
        _inicio.Resumen = _inicio.Resumen with { GananciaDelMes = -120_000m };

        ConLaPagina(Grande, (marco, _) =>
        {
            ColorDe(marco, "CifraDeGanancia").ShouldBe(ColorDelTema("SystemFillColorCriticalBrush"));
            ColorDe(marco, "DetalleDeDeudas").ShouldBe(ColorDelTema("SystemFillColorCriticalBrush"));
        });
    }

    [Fact]
    public void ConGananciaYSinVencidos_NadaVaEnRojo()
    {
        _inicio.Resumen = _inicio.Resumen with { ClientesVencidos = 0 };

        ConLaPagina(Grande, (marco, _) =>
        {
            ColorDe(marco, "CifraDeGanancia").ShouldBe(ColorDelTema("BrochaTextoTitulo"));
            ColorDe(marco, "DetalleDeDeudas").ShouldBe(ColorDelTema("TextFillColorSecondaryBrush"));
        });
    }

    [Fact]
    public void HoyVaResaltado_YCadaBarraTieneSuGlobo() => ConLaPagina(Grande, (marco, vm) =>
    {
        var columnas = Descendientes<UserControl>(Grafico(marco)).ToList();

        columnas.Select(c => c.ToolTip).ShouldBe(vm.Barras.Select(b => b.Lectura));
        var colores = columnas.Select(c => ((SolidColorBrush)Descendientes<Border>(c).Single().Background).Color).ToList();
        colores[^1].ShouldBe(ColorDelTema("BrochaGraficaPrincipal"));
        colores.SkipLast(1).Distinct().ShouldHaveSingleItem().ShouldBe(ColorDelTema("BrochaGraficaTenue"));
    });

    [Fact]
    public void UnNegocioSinVentas_VeQueHacer()
    {
        _inicio.Resumen = new(Hoy, 0, 0, 0, null, 0, 0, 0, Dias(new int[14]), [], HayVentas: false);

        ConLaPagina(Chica, (marco, _) =>
        {
            Grafico(marco).IsVisible.ShouldBeFalse();
            Textos(marco).Where(t => t.IsVisible).Select(t => t.Text).ShouldContain("Registre su primera venta");
            Descendientes<EstadoVacio>(marco).Single().Icono.ShouldBe(SymbolRegular.Cart24);
            NadaSeSale(marco);
        });
    }

    [Fact]
    public void LosBotones_LlevanASuPantalla() => ConLaPagina(Grande, (marco, _) =>
    {
        Tocar(Botones(marco).Single(b => Equals(b.Content, "Nueva venta")));
        _navegador.Pagina.ShouldBe(typeof(VenderPage));

        Tocar(Botones(marco).Single(b => Equals(b.Content, "Registrar gasto")));
        _navegador.Pagina.ShouldBe(typeof(GastosPage));

        Tocar(Botones(marco).Single(b => Equals(b.Content, "6 productos")));
        _navegador.Pagina.ShouldBe(typeof(ProductosPage));
    });

    // Volver a leer trae filas iguales: con el envoltorio de WPF, el lector se quedaría con las que ya no están.
    [Fact]
    public void DespuesDeVolverALeer_LosLectoresVenCadaDiaYCadaProducto() => ConLaPagina(Grande, (marco, vm) =>
    {
        var ventana = Window.GetWindow(marco);
        LectorDePantalla.Leer(ventana, "VentasPorDia").ShouldNotBeEmpty();
        LectorDePantalla.Leer(ventana, "ListaPorReponer").ShouldNotBeEmpty();

        vm.CargarAsync().IsCompletedSuccessfully.ShouldBeTrue();
        AplicacionDePrueba.Esperar();

        var dias = LectorDePantalla.Leer(ventana, "VentasPorDia");
        dias.Where(e => e.SeVe && e.Nombre.Contains(':')).Select(e => e.Nombre).ShouldBe(vm.Barras.Select(b => b.Lectura));
        var porReponer = LectorDePantalla.Leer(ventana, "ListaPorReponer");
        foreach (var fila in vm.PorReponer)
        {
            porReponer.ShouldContain(e => e.SeVe && e.Nombre == fila.Nombre);
        }

        porReponer.Count(e => e.SeVe && e.Nombre == "Agotado").ShouldBe(1);
        dias.Concat(porReponer).ShouldAllBe(e => !e.Nombre.Contains('{'));
    });

    private static void PasarAlSiguiente()
    {
        ((UIElement)Keyboard.FocusedElement).MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        AplicacionDePrueba.Esperar();
    }

    // La tecla de verdad: por el camino, la barra de desplazamiento de la página también atiende las flechas.
    private static void Oprimir(Key tecla)
    {
        var enfocado = (UIElement)Keyboard.FocusedElement;
        InputManager.Current.ProcessInput(new KeyEventArgs(
            Keyboard.PrimaryDevice, PresentationSource.FromVisual(enfocado), 0, tecla) { RoutedEvent = Keyboard.KeyDownEvent });
        AplicacionDePrueba.Esperar();
    }

    private static object? BarraEnfocada() => (Keyboard.FocusedElement as FrameworkElement)?.DataContext;

    private static GraficoDeBarras Grafico(Frame marco) => Descendientes<GraficoDeBarras>(marco).Single();

    private static Color ColorDe(Frame marco, string nombre) =>
        ((SolidColorBrush)Textos(marco).Single(t => t.Name == nombre).Foreground).Color;

    private static Color ColorDelTema(string brocha) =>
        ((SolidColorBrush)System.Windows.Application.Current.FindResource(brocha)).Color;

    private void ConLaPagina(Size tamano, Action<Frame, InicioViewModel> prueba) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var configuracion = new ConfiguracionFalsa();
        configuracion.Identidad = configuracion.Identidad with { NombreNegocio = "Variedades y Confecciones La Esquina del Centro" };
        var vm = new InicioViewModel(
            _inicio, _caja, configuracion, new ImagenesFalsas(), _navegador, new GastoPorRegistrar(),
            new RelojFijo(new DateTimeOffset(Hoy.ToDateTime(new TimeOnly(15, 0)), TimeSpan.FromHours(-5))), NullLogger<InicioViewModel>.Instance);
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
