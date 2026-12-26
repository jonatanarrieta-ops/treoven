using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using Ivranoq.Application.Ventas;
using Ivranoq.Desktop.Common;
using Ivranoq.Desktop.Tests.Caja;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Desktop.Ventas;
using Ivranoq.Desktop.Ventas.Lista;
using static Ivranoq.Desktop.Tests.Dobles.ArbolVisual;
using static Ivranoq.Desktop.Tests.Dobles.TamanoDePagina;
using static Ivranoq.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ivranoq.Desktop.Tests.Ventas.Lista;

[Collection(nameof(AplicacionDePrueba))]
public sealed class VentasPageTests(AplicacionDePrueba aplicacion)
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5));

    private static readonly string[] NuncaSeCortan = ["$ 125.250.000", " · 12:40 p.\u00a0m.", "Debe"];

    private static readonly string[] LasDosFechas = ["Desde", "Hasta"];

    private readonly ConsultaFalsa _consulta = new();
    private readonly CobrosFalsos _cobros = new();
    private readonly VentaPorAbrir _ventaPorAbrir = new();
    private readonly RelojFijo _reloj = new(Ahora);

    [Fact]
    public void AlReactivarLaVentanaOtroDia_ElAbonoEnBlancoTomaLaFechaNueva() => ConLaPagina((marco, vm) =>
    {
        _reloj.Ahora = Ahora.AddDays(1);

        PantallaDeCaja.Reactivar(Window.GetWindow(marco));

        vm.Detalle.Formularios.Abono.Fecha.ShouldBe(new DateTime(2026, 12, 16));
    });

    [Fact]
    public void LaLista_ConMilVentas_SoloDibujaLasQueSeVen()
    {
        _consulta.Ventas = MilVentas();

        ConLaPagina((marco, vm) =>
        {
            vm.Ventas.Count.ShouldBe(1000);
            Descendientes<ListBoxItem>(marco).Count().ShouldBeInRange(1, 59);
        });
    }

    [Fact]
    public void LaLista_AlAbrir_NoEligeNinguna() => ConLaPagina((marco, vm) =>
    {
        marco.Navigate(new VentasPage(vm));
        AplicacionDePrueba.Esperar();

        vm.Ventas.Count.ShouldBe(2);
        Lista(marco).SelectedItem.ShouldBeNull();
        vm.VentaSeleccionada.ShouldBeNull();
        _consulta.Detalles.ShouldBe(0);
    });

    [Fact]
    public void VentaPedida_QuedaElegidaYALaVista()
    {
        _consulta.Ventas = MilVentas();
        var pedida = _consulta.Ventas[700];
        _ventaPorAbrir.Pedir(pedida.Id, pedida.Numero);

        ConLaPagina((marco, vm) =>
        {
            vm.VentaSeleccionada!.Venta.Id.ShouldBe(pedida.Id);
            EstaALaVista(marco, vm.VentaSeleccionada);

            // Refrescar rehace las filas y devuelve la lista arriba.
            vm.Detalle.SaldarCommand.Execute(null);
            AplicacionDePrueba.Esperar();

            vm.VentaSeleccionada!.Venta.Id.ShouldBe(pedida.Id);
            EstaALaVista(marco, vm.VentaSeleccionada);
        });
    }

    [Fact]
    public void IrAOtraPantalla_NoSueltaLaEleccionNiVuelveABuscar() => ConLaPagina((marco, vm) =>
    {
        vm.Estados[1].EsElegida = true;
        Lista(marco).SelectedIndex = 0;
        AplicacionDePrueba.Esperar();
        int busquedas = _consulta.Busquedas;
        int detalles = _consulta.Detalles;

        marco.Navigate(new Page());
        AplicacionDePrueba.Esperar();

        vm.VentaSeleccionada.ShouldNotBeNull();
        vm.Fechas.Seleccionado.ShouldNotBeNull();
        vm.EstadoSeleccionado!.Nombre.ShouldBe("Deben");
        (_consulta.Busquedas, _consulta.Detalles).ShouldBe((busquedas, detalles));
    });

    [Fact]
    public void Filtros_ElegirUno_DejaSoloEseMarcado() => ConLaPagina((marco, _) =>
    {
        Descendientes<RadioButton>(marco).Single(r => Equals(r.Content, "Anuladas")).IsChecked = true;
        AplicacionDePrueba.Esperar();

        Descendientes<RadioButton>(marco).Where(r => r.IsChecked == true).Select(r => r.Content).ShouldBe(["Anuladas"]);
        _consulta.UltimoFiltro!.Estado.ShouldBe(EstadoVenta.Anulada);
    });

    [Fact]
    public void F2_LlevaAlBuscador_YSoloMientrasLaPaginaEstaAbierta() => ConLaPagina((marco, _) =>
    {
        var buscador = Descendientes<TextBox>(marco).Single(t => t.Name == "Buscador");

        Presionar(marco, Key.F2).ShouldBeTrue();
        buscador.IsKeyboardFocused.ShouldBeTrue();

        marco.Navigate(new Page());
        AplicacionDePrueba.Esperar();
        Presionar(marco, Key.F2).ShouldBeFalse();
    });

    [Fact]
    public void LosLectoresDePantalla_OyenLaVentaYElDia() => ConLaPagina((marco, vm) =>
    {
        var lista = UIElementAutomationPeer.CreatePeerForElement(Lista(marco));

        var nombres = Elementos(lista).Select(e => e.GetName()).ToList();

        nombres.ShouldContain(vm.Ventas[0].Lectura);
        nombres.ShouldContain("Ayer, lunes 14");
        nombres.ShouldAllBe(n => !n.Contains('{'));
    });

    [Theory]
    [InlineData(AnchoChico)]
    [InlineData(AnchoGrande)]
    public void Fila_ConTodoLleno_MuestraCompletosElTotalLaHoraYElEstado(double ancho)
    {
        _consulta.Ventas =
        [
            Venta(new DateTime(2026, 12, 14, 12, 40, 0), 125_250_000m) with
            {
                Cliente = "Luisa Fernanda Pérez Castañeda",
                Productos = "Chaqueta de cuero legítimo forrada, Tenis edición limitada coleccionista y 3 más",
                Saldo = 1m,
                Muestra = [new("Chaqueta", null), new("Tenis", null), new("Saco", null)],
            },
        ];

        ConLaPagina((marco, _) =>
        {
            var fila = Descendientes<ListBoxItem>(marco).Single();
            var textos = Descendientes<TextBlock>(fila).ToList();
            foreach (string completo in NuncaSeCortan)
            {
                var texto = textos.Single(t => t.Text == completo);
                texto.ActualWidth.ShouldBeGreaterThanOrEqualTo(AnchoNatural(texto) - 0.5, completo);
                double derecha = texto.TranslatePoint(new Point(texto.ActualWidth, 0), fila).X;
                derecha.ShouldBeLessThanOrEqualTo(fila.ActualWidth, completo);
            }

            textos.Single(t => t.Text.StartsWith("Chaqueta", StringComparison.Ordinal)).ActualWidth.ShouldBeGreaterThan(20);
            Descendientes<TextBox>(marco).Single(t => t.Name == "Buscador").ActualWidth.ShouldBeGreaterThanOrEqualTo(180);
        }, ancho);
    }

    // El alto es el que tenía la lista cuando las fechas estaban dentro de la página.
    [Theory]
    [InlineData(AnchoChico, AltoSinDeslizar, 400)]
    [InlineData(AnchoGrande, AltoGrande, 500)]
    public void ElegirFechas_LasDosVanJuntas_YLaListaConservaSuAlto(double ancho, double alto, double lista) => ConLaPagina((marco, vm) =>
    {
        Window.GetWindow(marco).Height = alto + 60;
        marco.Height = alto;
        var periodos = Descendientes<ComboBox>(marco).Single(c => AutomationProperties.GetName(c) == "Periodo");
        var antes = periodos.TranslatePoint(default, marco);

        periodos.SelectedItem = vm.Fechas.Opciones.Single(o => o.Periodo == Periodo.Rango);
        AplicacionDePrueba.Esperar();

        periodos.TranslatePoint(default, marco).ShouldBe(antes);
        double limite = Descendientes<TextBox>(marco).Single(t => t.Name == "Buscador").TranslatePoint(default, marco).X;
        var fechas = LasDosFechas
            .Select(n => Descendientes<DatePicker>(marco).Single(d => AutomationProperties.GetName(d) == n)).ToList();
        fechas.ShouldAllBe(f => f.IsVisible && f.TranslatePoint(new Point(f.ActualWidth, 0), marco).X <= limite);
        fechas.Select(f => f.TranslatePoint(default, marco).Y).Distinct().ShouldHaveSingleItem();
        Lista(marco).ActualHeight.ShouldBeGreaterThanOrEqualTo(lista);
    }, ancho);

    [Fact]
    public void VentaAnulada_LlevaElMontoTachado()
    {
        var dia = new DateTime(2026, 12, 15, 9, 0, 0);
        _consulta.Ventas = [Venta(dia, 85_000m, anulada: true), Venta(dia, 48_000m)];

        ConLaPagina((marco, _) =>
        {
            var textos = Descendientes<TextBlock>(Lista(marco)).ToList();

            textos.Single(t => t.Name == "Monto" && t.Text == "$ 85.000").TextDecorations.ShouldBe(TextDecorations.Strikethrough);
            textos.Single(t => t.Name == "Monto" && t.Text == "$ 48.000").TextDecorations.ShouldBeEmpty();
        });
    }

    [Fact]
    public void AyudaDeUnaFila_SaleSoloDeLoQueEstaRecortado()
    {
        const string LargoDeMas = "Chaqueta de cuero legítimo forrada, Tenis edición limitada coleccionista y 3 más";
        _consulta.Ventas = [Venta(new DateTime(2026, 12, 14, 12, 40, 0), 85_000m) with { Cliente = "Laura", Productos = LargoDeMas }];

        ConLaPagina((marco, _) =>
        {
            var fila = Descendientes<ListBoxItem>(marco).Single();
            var textos = Descendientes<TextBlock>(fila).ToList();

            var productos = textos.Single(t => t.Text == LargoDeMas);
            AyudaFlotante.Sale(productos).ShouldBeTrue();
            productos.ToolTip.ShouldBe(LargoDeMas);
            AyudaFlotante.Sale(textos.Single(t => t.Text == "Laura")).ShouldBeFalse();
        });
    }

    [Fact]
    public void AchicarLaVentana_LasTarjetasSiguenElAnchoDeLaLista()
    {
        _consulta.Ventas = [.. MilVentas().Select(v => v with { Productos = "Chaqueta de cuero legítimo forrada, Bota de montaña y 3 más" })];

        ConLaPagina((marco, _) =>
        {
            Lista(marco).SelectedIndex = 6;
            AplicacionDePrueba.Esperar();
            foreach (double ancho in new double[] { AnchoChico, AnchoGrande, 700, AnchoChico })
            {
                marco.Width = ancho;
                AplicacionDePrueba.Esperar();

                Descendientes<ListBoxItem>(marco).Select(f => f.ActualWidth).Distinct()
                    .ShouldHaveSingleItem().ShouldBe(Lista(marco).ActualWidth - 14, 1, $"{ancho}");
            }
        }, AnchoGrande);
    }

    [Fact]
    public void TrasUnError_ElBotonDeGuardarSigueALaVista() => ConLaPagina((marco, vm) =>
    {
        marco.Height = AltoChico;
        _cobros.Error = "El abono no puede ser mayor que lo que se debe.";
        Lista(marco).SelectedIndex = 0;
        vm.Detalle.AbrirCommand.Execute(FormularioDeVenta.Abono);
        vm.Detalle.Formularios.Abono.Monto = "999.000";
        AplicacionDePrueba.Esperar();

        vm.Detalle.RegistrarAbonoCommand.Execute(null);
        AplicacionDePrueba.Esperar();

        vm.Detalle.Aviso.EstaVisible.ShouldBeTrue();
        var panel = Descendientes<PanelDetalleDeVenta>(marco).Single();
        var guardar = Descendientes<Button>(panel).Single(b => Equals(b.Content, "Guardar abono"));
        guardar.TranslatePoint(new Point(0, guardar.ActualHeight), panel).Y.ShouldBeLessThanOrEqualTo(panel.ActualHeight);
        guardar.TranslatePoint(new Point(0, guardar.ActualHeight), marco).Y.ShouldBeLessThanOrEqualTo(marco.ActualHeight);
    });

    [Fact]
    public void Filtros_LosLectoresDePantallaLeenSoloSuNombre() => ConLaPagina((marco, vm) =>
    {
        var leido = LectorDePantalla.Leer(Window.GetWindow(marco), "Filtros");

        leido.Select(e => e.Nombre).Distinct().ShouldBe(vm.Estados.Select(e => e.Nombre));
    });

    private static List<VentaResumen> MilVentas() =>
        [.. Enumerable.Range(0, 1000).Select(i => Venta(new DateTime(2026, 12, 15, 9, 0, 0).AddHours(-i), 1_250_000m, numero: 1000 - i))];

    private void ConLaPagina(Action<Frame, VentasViewModel> prueba, double ancho = AnchoChico) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var detalle = new DetalleVentaViewModel(
            _consulta, new VentasFalsas(), _cobros, new ImagenesFalsas(), new DialogosFalsos(), new RecibosFalsos().ViewModel(), _reloj);
        var vm = new VentasViewModel(_consulta, detalle, _ventaPorAbrir, new ImagenesFalsas(), _reloj);
        var marco = new Frame { NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden, Width = ancho };
        var ventana = new Window { Content = marco, Width = ancho + 40, Height = 600 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            marco.Navigate(new VentasPage(vm));
            AplicacionDePrueba.Esperar();
            prueba(marco, vm);
        }
        finally
        {
            ventana.Close();
        }
    });

    private static void EstaALaVista(Frame marco, FilaDeVenta venta)
    {
        var lista = Lista(marco);
        var fila = (FrameworkElement?)Descendientes<ListBoxItem>(lista).SingleOrDefault(f => Equals(f.DataContext, venta));
        double arriba = fila.ShouldNotBeNull().TranslatePoint(default, lista).Y;
        arriba.ShouldBeInRange(-1, lista.ActualHeight - fila!.ActualHeight + 7);
    }

    private static bool Presionar(Frame marco, Key tecla)
    {
        var tecleo = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(marco)!, 0, tecla)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
        };
        marco.RaiseEvent(tecleo);
        AplicacionDePrueba.Esperar();
        return tecleo.Handled;
    }

    private static double AnchoNatural(TextBlock texto)
    {
        var copia = new TextBlock
        {
            Text = texto.Text,
            FontFamily = texto.FontFamily,
            FontSize = texto.FontSize,
            FontWeight = texto.FontWeight,
        };
        copia.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return copia.DesiredSize.Width;
    }

    private static ListBox Lista(Frame marco) => Descendientes<ListBox>(marco).Single(l => l.Name == "Lista");

    private static IEnumerable<AutomationPeer> Elementos(AutomationPeer raiz) =>
        (raiz.GetChildren() ?? []).SelectMany(e => Elementos(e).Prepend(e));
}
