using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using Ledger.Application.Compras;
using Ledger.Desktop.Common;
using Ledger.Desktop.Compras;
using Ledger.Desktop.Tests.Dobles;
using static Ledger.Desktop.Tests.Compras.ComprasDePrueba;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Dobles.TextosDibujados;

namespace Ledger.Desktop.Tests.Compras;

// 818 x 562 y 1018 x 662: lo que le queda a la página en ventanas de 900 x 600 y de 1100 x 700.
[Collection(nameof(AplicacionDePrueba))]
public sealed class ComprasPageTests(AplicacionDePrueba aplicacion)
{
    private const string NombreLargo = "Distribuidora de calzado y marroquinería El Porvenir de Rionegro S. A. S.";

    [Fact]
    public void LaLista_ConMilCompras_SoloDibujaLasQueSeVen() => ConLaPagina(MilCompras, (marco, tienda) =>
    {
        tienda.ViewModel.Compras.Count.ShouldBe(1000);
        Descendientes<ListBoxItem>(marco).Count().ShouldBeInRange(1, 59);
    });

    [Fact]
    public void AlAbrir_NoEligeNinguna() => ConLaPagina(DeLaPlantilla, (marco, tienda) =>
    {
        // Otra página con las compras ya leídas: ahí es donde la lista elegiría sola la primera.
        marco.Navigate(new ComprasPage(tienda.ViewModel));
        AplicacionDePrueba.Esperar();

        Lista(marco).Items.Count.ShouldBe(4);
        Lista(marco).SelectedItem.ShouldBeNull();
        Textos(marco).ShouldContain("Elija una compra para ver su detalle.");
        tienda.Servicio.Detalles.ShouldBe(0);
    });

    [Theory]
    [InlineData(818, 562)]
    [InlineData(1018, 662)]
    public void ConMillones_NoSeCortaNingunaCifra(double ancho, double alto) => ConLaPagina(
        tienda => tienda.Servicio.Guardadas.Add(Compra(12, new(2026, 12, 21), NombreLargo, 1_250_000m,
            Linea("Tenis edición limitada coleccionista con caja firmada", 1_250, 12_500_000m, 12_501_000m),
            Linea("Chaqueta de cuero legítimo forrada en lana de oveja", 3, 12_500_000m, 12_500_333m),
            Linea("Saco con capota", 1, 9_000m),
            Linea("Gorra", 1, 9_000m))),
        (marco, tienda) =>
        {
            Lista(marco).SelectedIndex = 0;
            AplicacionDePrueba.Esperar();

            var fila = Descendientes<ListBoxItem>(marco).Single();
            EstanCompletos(fila, "21", "lun", "$ 15.663.768.000", "1.255 unidades");
            Descendientes<TextBlock>(fila).Single(t => t.Text == NombreLargo).ActualWidth.ShouldBeGreaterThan(80);
            EstanCompletos(Con<FrameworkElement>(marco, "Cifras"), "$ 15.663.768.000", "1.255", "1");

            var panel = Panel(marco);
            EstanCompletos(
                panel, "1.250 × $ 12.500.000", "$ 15.625.000.000", "Con los cargos, cada una sale en $ 12.501.000", "$ 37.500.000",
                "1.255 unidades", "$ 15.662.518.000", "$ 1.250.000");
            Descendientes<TextBlock>(panel).Count(t => t.IsVisible && t.Text == "$ 15.663.768.000").ShouldBe(2);
        },
        ancho,
        alto);

    [Theory]
    [InlineData(818, 562)]
    [InlineData(1018, 662)]
    public void Anular_SiempreALaVista_AunqueLaCompraSeaLarga(double ancho, double alto) => ConLaPagina(CompraLarga, (marco, _) =>
    {
        Lista(marco).SelectedIndex = 0;
        AplicacionDePrueba.Esperar();

        var panel = Panel(marco);
        var anular = Descendientes<Button>(panel).Single(b => b.Content is "Anular compra");
        anular.IsVisible.ShouldBeTrue();
        anular.TranslatePoint(new Point(0, anular.ActualHeight), panel).Y.ShouldBeLessThan(panel.ActualHeight);
        Con<ScrollViewer>(panel, "Desplazamiento").ScrollableHeight.ShouldBeGreaterThan(0);
    }, ancho, alto);

    [Fact]
    public void ElegirOtra_ElDetalleEmpiezaPorArriba() => ConLaPagina(CompraLarga, (marco, _) =>
    {
        Lista(marco).SelectedIndex = 0;
        AplicacionDePrueba.Esperar();
        var barra = Con<ScrollViewer>(Panel(marco), "Desplazamiento");
        barra.ScrollToBottom();
        AplicacionDePrueba.Esperar();
        barra.VerticalOffset.ShouldBeGreaterThan(0);

        Lista(marco).SelectedIndex = 1;
        AplicacionDePrueba.Esperar();

        barra.VerticalOffset.ShouldBe(0);
    });

    [Fact]
    public void Anulada_VaTachadaYSuPanelDiceCuandoYPorQue() => ConLaPagina(DeLaPlantilla, (marco, tienda) =>
    {
        Con<CheckBox>(marco, "Anuladas").IsChecked = true;
        AplicacionDePrueba.Esperar();
        tienda.Elegir(8);
        AplicacionDePrueba.Esperar();

        var montos = Descendientes<TextBlock>(Lista(marco)).Where(t => t.Name == "Monto").ToList();
        montos.Single(t => t.Text == "$ 390.000").TextDecorations.ShouldBe(TextDecorations.Strikethrough);
        montos.Single(t => t.Text == "$ 1.580.000").TextDecorations.ShouldBeEmpty();

        var panel = Panel(marco);
        Con<TextBlock>(panel, "Total").TextDecorations.ShouldBe(TextDecorations.Strikethrough);
        Textos(panel).ShouldContain("Anulada · 6 nov., 9:05 a.\u00a0m.");
        Textos(panel).ShouldContain("Se registró dos veces. Las unidades salieron del inventario.");
        Descendientes<Button>(panel).Single(b => b.Content is "Anular compra").IsVisible.ShouldBeFalse();
    });

    [Fact]
    public void NotaYContacto_SoloSiLosTiene() => ConLaPagina(
        tienda =>
        {
            tienda.ConLasDeLaPlantilla();
            tienda.Servicio.Guardadas[0] = tienda.Numero(12) with { Contacto = "300 555 0142", Nota = "Llegó en dos cajas" };
        },
        (marco, tienda) =>
        {
            tienda.Elegir(12);
            AplicacionDePrueba.Esperar();
            Textos(Panel(marco)).ShouldContain("300 555 0142");
            Textos(Panel(marco)).ShouldContain("Llegó en dos cajas");
            Textos(Panel(marco)).ShouldContain("Envío y otros cargos");

            tienda.Elegir(11);
            AplicacionDePrueba.Esperar();
            Con<TextBlock>(marco, "Contacto").IsVisible.ShouldBeFalse();
            Con<TextBlock>(marco, "Nota").IsVisible.ShouldBeFalse();
            Textos(Panel(marco)).ShouldNotContain("Envío y otros cargos");
        });

    [Fact]
    public void SinCompras_InvitaARegistrarLaPrimeraConUnSoloBoton() => ConLaPagina(_ => { }, (marco, tienda) =>
    {
        Textos(marco).ShouldContain("Todavía no hay compras.");
        var nueva = Descendientes<Button>(marco).Where(b => b.IsVisible && b.Content is "Nueva compra").ShouldHaveSingleItem();
        Con<FrameworkElement>(marco, "Buscador").IsVisible.ShouldBeFalse();

        tienda.Ventanas.Nueva = Compra(1, new(2026, 12, 22), "Temu", 0m, Linea("Termo", 1, 9_000m));
        nueva.Command.Execute(null);
        AplicacionDePrueba.Esperar();

        Textos(marco).ShouldNotContain("Todavía no hay compras.");
        Textos(marco).ShouldContain("Diciembre");
        Descendientes<Button>(marco).Where(b => b.IsVisible && b.Content is "Nueva compra").ShouldHaveSingleItem();
    });

    [Fact]
    public void SinResultados_LoDice_YElAvisoDeLaAnuladaSigueALaVista() => ConLaPagina(
        tienda => tienda.Servicio.Guardadas.Add(Compra(1, new(2026, 12, 22), "Temu", 0m, Linea("Termo", 1, 9_000m))),
        (marco, tienda) =>
        {
            tienda.Elegir(1);
            tienda.Dialogos.TextoEscrito = "Error";
            AplicacionDePrueba.Esperar();

            Descendientes<Button>(marco).Single(b => b.Content is "Anular compra").Focus();
            Presionar(Key.Enter);

            Textos(marco).ShouldContain("No hay compras con estos filtros.");
            var aviso = Descendientes<Wpf.Ui.Controls.InfoBar>(marco).Single();
            (aviso.IsVisible, aviso.IsOpen).ShouldBe((true, true));
            aviso.Message.ShouldStartWith("Compra N° 1 anulada.");
            Con<TextBox>(marco, "Buscador").IsKeyboardFocused.ShouldBeTrue();
        });

    // Si las dos fechas y el buscador no caben en la línea, baja el buscador; el periodo no se mueve.
    [Theory]
    [InlineData(818, 562, 260)]
    [InlineData(1018, 662, 380)]
    public void ElegirFechas_TodoCabe_YLaListaConservaSuAlto(double ancho, double alto, double lista) => ConLaPagina(DeLaPlantilla, (marco, tienda) =>
    {
        var periodo = Descendientes<ComboBox>(marco).Single(c => c.IsVisible && c.ItemsSource == Periodos.Opciones);
        var antes = periodo.TranslatePoint(default, marco);

        tienda.ViewModel.Fechas.Seleccionado = Periodos.Opciones.Single(o => o.Periodo == Periodo.Rango);
        AplicacionDePrueba.Esperar();

        periodo.TranslatePoint(default, marco).ShouldBe(antes);
        double limite = Con<CheckBox>(marco, "Anuladas").TranslatePoint(default, marco).X;
        var fechas = Descendientes<DatePicker>(marco).ToList();
        fechas.Count.ShouldBe(2);
        fechas.Append<FrameworkElement>(Con<TextBox>(marco, "Buscador"))
            .ShouldAllBe(f => f.IsVisible && f.TranslatePoint(new Point(f.ActualWidth, 0), marco).X <= limite);
        Lista(marco).ActualHeight.ShouldBeGreaterThanOrEqualTo(lista);
    }, ancho, alto);

    [Fact]
    public void Teclado_F2Busca_YTabEntraUnaVezALaLista() => ConLaPagina(DeLaPlantilla, (marco, tienda) =>
    {
        tienda.Elegir(12);
        AplicacionDePrueba.Esperar();
        Descendientes<ComboBox>(marco).First().Focus();

        Presionar(Key.F2);
        ((FrameworkElement)Keyboard.FocusedElement).Name.ShouldBe("Buscador");
        Presionar(Key.Tab);
        ((FrameworkElement)Keyboard.FocusedElement).Name.ShouldBe("Anuladas");
        Presionar(Key.Tab);
        Keyboard.FocusedElement.ShouldBeOfType<ListBoxItem>().IsSelected.ShouldBeTrue();

        Presionar(Key.Down);
        tienda.Detalle.Compra!.Numero.ShouldBe(11);

        Presionar(Key.Tab);
        ((Button)Keyboard.FocusedElement).Content.ShouldBe("Anular compra");
    });

    // Sin fotos que tocar, el teclado no tendría cómo bajar.
    [Fact]
    public void Teclado_UnaCompraLargaSePuedeRecorrer() => ConLaPagina(CompraLarga, (marco, _) =>
    {
        Lista(marco).SelectedIndex = 0;
        AplicacionDePrueba.Esperar();
        Descendientes<ListBoxItem>(marco).First().Focus();

        Presionar(Key.Tab);
        Presionar(Key.Next);

        Con<ScrollViewer>(Panel(marco), "Desplazamiento").VerticalOffset.ShouldBeGreaterThan(0);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Teclado_AlAnular_ElFocoVuelveALaLista(bool mostrarAnuladas) => ConLaPagina(DeLaPlantilla, (marco, tienda) =>
    {
        tienda.ViewModel.MostrarAnuladas = mostrarAnuladas;
        tienda.Elegir(11);
        tienda.Dialogos.TextoEscrito = "Error";
        AplicacionDePrueba.Esperar();
        Descendientes<Button>(marco).Single(b => b.Content is "Anular compra").Focus().ShouldBeTrue();

        Presionar(Key.Enter);

        tienda.Servicio.Anuladas.Count.ShouldBe(1);
        Lista(marco).IsKeyboardFocusWithin.ShouldBeTrue();
        Keyboard.FocusedElement.ShouldBeOfType<ListBoxItem>().IsSelected.ShouldBe(mostrarAnuladas);
    });

    // Como quien cambia los filtros y abre "Nueva compra" antes de que termine la búsqueda.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RecargarConOtraVentanaEncima_NoIntentaQuitarleElFoco(bool hayCompras) => ConLaPagina(DeLaPlantilla, (marco, tienda) =>
        AplicacionDePrueba.ConOtraVentanaEncima(Con<CheckBox>(marco, "Anuladas"), () =>
        {
            tienda.Servicio.Guardadas.RemoveAll(c => !hayCompras && !c.Anulada);
            tienda.ViewModel.Fechas.Seleccionado = Periodos.Opciones.Single(o => o.Periodo == Periodo.MesAnterior);
        }));

    [Fact]
    public void LosLectoresDePantalla_OyenMesesComprasYDetalle() => ConLaPagina(DeLaPlantilla, (marco, tienda) =>
    {
        tienda.Elegir(12);
        AplicacionDePrueba.Esperar();
        var ventana = Window.GetWindow(marco);

        var lista = Nombres(ventana, "Lista");
        lista.ShouldContain("Diciembre");
        lista.ShouldContain(tienda.ViewModel.Compras[0].Lectura);
        lista.ShouldAllBe(n => !n.Contains('{') && !n.Contains("DeCompra"));

        var pagina = Nombres(ventana, "Marco");
        pagina.ShouldContain("Buscar por proveedor o producto");
        pagina.ShouldContain("Ver la foto de Jean clásico azul");
        pagina.ShouldContain("Con los cargos, cada una sale en $ 53.629");
        pagina.ShouldNotContain(n => n.Contains("LineaComprada"));
    });

    private static void DeLaPlantilla(ComprasDePrueba tienda) => tienda.ConLasDeLaPlantilla();

    private static void MilCompras(ComprasDePrueba tienda) => tienda.Servicio.Guardadas.AddRange(Enumerable.Range(0, 1000).Select(i =>
        Compra(1000 - i, new DateOnly(2026, 12, 22).AddDays(-i), "Temu", 0m, Linea("Termo", 1, 9_000m))));

    private static void CompraLarga(ComprasDePrueba tienda)
    {
        LineaDetalle[] lineas = [.. Enumerable.Range(1, 25).Select(i => Linea($"Producto {i}", i, 9_000m))];
        tienda.Servicio.Guardadas.Add(Compra(2, new(2026, 12, 21), "Temu", 0m, lineas));
        tienda.Servicio.Guardadas.Add(Compra(1, new(2026, 12, 20), "Shein", 0m, lineas));
    }

    private void ConLaPagina(
        Action<ComprasDePrueba> preparar, Action<Frame, ComprasDePrueba> prueba, double ancho = 1018, double alto = 662) => aplicacion.Ejecutar(() =>
    {
        var tienda = new ComprasDePrueba();
        preparar(tienda);
        var marco = new Frame
        {
            Name = "Marco", NavigationUIVisibility = NavigationUIVisibility.Hidden, Width = ancho, Height = alto,
        };
        var ventana = new Window { Content = marco, Width = ancho + 40, Height = alto + 60 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            marco.Navigate(new ComprasPage(tienda.ViewModel));
            AplicacionDePrueba.Esperar();
            prueba(marco, tienda);
        }
        finally
        {
            ventana.Close();
        }
    });

    private static void Presionar(Key tecla)
    {
        Teclado.Presionar(tecla);
        AplicacionDePrueba.Esperar();
    }

    private static ListBox Lista(Frame marco) => Con<ListBox>(marco, "Lista");

    private static PanelDeCompra Panel(Frame marco) => Descendientes<PanelDeCompra>(marco).Single();

    private static List<string> Textos(DependencyObject raiz) =>
        [.. Descendientes<TextBlock>(raiz).Where(t => t.IsVisible).Select(t => t.Text)];

    private static T Con<T>(DependencyObject raiz, string nombre)
        where T : FrameworkElement => Descendientes<T>(raiz).Single(e => e.Name == nombre);

    private static List<string> Nombres(Window ventana, string elemento) =>
        [.. LectorDePantalla.Leer(ventana, elemento).Select(e => e.Nombre).Where(n => n.Length > 0)];
}
