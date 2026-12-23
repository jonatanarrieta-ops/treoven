using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Navigation;
using Ledger.Desktop.Common;
using Ledger.Desktop.Inventario;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Inventario;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;
using static Ledger.Desktop.Tests.Dobles.TextosDibujados;
using static Ledger.Desktop.Tests.Inventario.InventarioFalso;

namespace Ledger.Desktop.Tests.Inventario;

// 818 x 562 y 1018 x 662: lo que le queda a la página en ventanas de 900 x 600 y de 1100 x 700.
[Collection(nameof(AplicacionDePrueba))]
public sealed class KardexPageTests(AplicacionDePrueba aplicacion)
{
    private const string NombreLargo = "Chaqueta de cuero legítimo forrada en lana de oveja con capucha desmontable y puños tejidos a mano, talla única";

    [Fact]
    public void LineaDeTiempo_ConMuchosMovimientos_SoloDibujaLosQueSeVen() => ConLaPagina(TrescientosMovimientos, (marco, kardex) =>
    {
        kardex.ViewModel.Movimientos.Count.ShouldBe(300);
        Descendientes<ListBoxItem>(marco).Count().ShouldBeInRange(1, 59);
    });

    [Theory]
    [InlineData(818, 562)]
    [InlineData(1018, 662)]
    public void ConMillonesYNombreLargo_NoCortaCifras_YElFormularioSeVe(double ancho, double alto) => ConLaPagina(
        kardex =>
        {
            kardex.Inventario.Producto = kardex.Inventario.Producto with
            {
                Nombre = NombreLargo, Costo = 11_250_000m, PrecioVenta = 12_500_000m, StockActual = 12_500, StockMinimo = 1_200,
            };
            kardex.Inventario.Movimientos.Clear();
            kardex.Inventario.Movimientos.Add(
                De(TipoMovimiento.EntradaCompra, 11_250, 12_500, KardexDePrueba.Ahora, 11_250_000m, 10_750_000m, compra: 12, contraparte: "Textiles del Norte"));
            kardex.Inventario.Movimientos.Add(De(TipoMovimiento.StockInicial, 1_250, 1_250, KardexDePrueba.Ahora.AddDays(-20), anterior: null));
        },
        (marco, _) =>
        {
            var tarjeta = Con<Border>(marco, "Tarjeta");
            EstanCompletos(tarjeta, "$ 11.250.000", "$ 12.500.000", "12.500", "1.200", "Registrar ajuste");
            foreach (var texto in Descendientes<TextBlock>(tarjeta).Where(t => t.Text is "1.200" or "Registrar ajuste"))
            {
                texto.TranslatePoint(new Point(0, texto.ActualHeight), tarjeta).Y.ShouldBeLessThan(tarjeta.ActualHeight, texto.Text);
            }

            // Si falta alto, lo que se achica es la foto.
            Descendientes<FotoDeProducto>(tarjeta).Single().ActualHeight.ShouldBeGreaterThan(25);

            var lista = Con<ListBox>(marco, "Lista");
            EstanCompletos(lista, "+11.250", "+1.250", "El precio real pasó de $ 10.750.000 a $ 11.250.000");
            foreach (var queda in Descendientes<TextBlock>(lista).Where(t => t.Text.StartsWith("Queda", StringComparison.Ordinal)))
            {
                queda.TranslatePoint(new Point(queda.ActualWidth, 0), lista).X.ShouldBeLessThan(lista.ActualWidth);
            }
        },
        ancho,
        alto);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ElCursorVaALasUnidades_SoloSiSeVieneAAjustar(bool ajustar) => ConLaPagina(
        _ => { },
        (marco, _) => Con<TextBox>(marco, "Unidades").IsKeyboardFocused.ShouldBe(ajustar),
        ajustar: ajustar);

    // Quien sale antes de que termine de leer ya está escribiendo en otra pantalla.
    [Fact]
    public void SiYaSeSalioDeLaPagina_ElCursorNoVaALasUnidades()
    {
        var lectura = new TaskCompletionSource();
        ConLaPagina(
            kardex => kardex.Inventario.AlConsultar = () => lectura.Task,
            (marco, _) =>
            {
                var pagina = (KardexPage)marco.Content;
                var unidades = Con<TextBox>(marco, "Unidades");
                bool loIntento = false;
                marco.Navigate(new Page { Content = new TextBox() });
                AplicacionDePrueba.Esperar();
                pagina.IsLoaded.ShouldBeFalse();
                unidades.GotFocus += (_, _) => loIntento = true;

                lectura.SetResult();
                AplicacionDePrueba.Esperar();

                loIntento.ShouldBeFalse();
            },
            ajustar: true);
    }

    // El producto se eliminó mientras se leía: quien ya está en otra pantalla no debe ser llevado a Productos.
    [Fact]
    public void SiYaSeSalioDeLaPagina_UnProductoQueNoExisteNoAvisaNiCambiaDePantalla()
    {
        var lectura = new TaskCompletionSource();
        ConLaPagina(
            kardex =>
            {
                kardex.Inventario.Existe = false;
                kardex.Inventario.AlConsultar = () => lectura.Task;
            },
            (marco, kardex) =>
            {
                marco.Navigate(new Page { Content = new TextBox() });
                AplicacionDePrueba.Esperar();

                lectura.SetResult();
                AplicacionDePrueba.Esperar();

                kardex.Navegador.Pagina.ShouldBeNull();
                kardex.Dialogos.UltimoAviso.ShouldBeNull();
            });
    }

    [Fact]
    public void Teclado_SePuedeAjustarSinRaton_YTabEntraUnaVezALaLista() => ConLaPagina(
        _ => { },
        (marco, kardex) =>
        {
            kardex.ViewModel.Ajuste.Cantidad = "4";
            Presionar(Key.Tab);
            Con<ComboBox>(marco, "Motivo").IsKeyboardFocusWithin.ShouldBeTrue();
            kardex.ViewModel.Ajuste.Motivo = "Conteo físico";
            Presionar(Key.Tab);
            ((Button)Keyboard.FocusedElement).Content.ShouldBe("Registrar ajuste");
            Presionar(Key.Enter);

            Con<TextBlock>(marco, "Stock").Text.ShouldBe("30");
            Descendientes<Wpf.Ui.Controls.InfoBar>(marco).Single().IsOpen.ShouldBeTrue();

            // Entre el botón y la lista, a lo sumo, está el botón que cierra el aviso.
            for (int i = 0; i < 2 && Keyboard.FocusedElement is not ListBoxItem; i++)
            {
                Presionar(Key.Tab);
            }

            var fila = Keyboard.FocusedElement.ShouldBeOfType<ListBoxItem>();
            Presionar(Key.Down);
            Keyboard.FocusedElement.ShouldBeOfType<ListBoxItem>().ShouldNotBe(fila);
            Presionar(Key.Tab);
            Keyboard.FocusedElement.ShouldNotBeOfType<ListBoxItem>();
        },
        ajustar: true);

    [Fact]
    public void Flechas_CambianEntreEntranYSalen_YConservanLoEscrito() => ConLaPagina(_ => { }, (marco, kardex) =>
    {
        var ajuste = kardex.ViewModel.Ajuste;
        (ajuste.Cantidad, ajuste.Motivo) = ("4", "Se mojaron en la bodega");
        Opcion(marco, "Entran").Focus().ShouldBeTrue();

        Presionar(Key.Right);
        (Opcion(marco, "Salen").IsKeyboardFocused, ajuste.EsEntrada).ShouldBe((true, false));
        Presionar(Key.Left);
        (Opcion(marco, "Entran").IsKeyboardFocused, ajuste.EsEntrada).ShouldBe((true, true));

        (Con<TextBox>(marco, "Unidades").Text, Con<ComboBox>(marco, "Motivo").Text).ShouldBe(("4", "Se mojaron en la bodega"));
        (ajuste.Cantidad, ajuste.Motivo).ShouldBe(("4", "Se mojaron en la bodega"));
    });

    [Fact]
    public void AlLlegarAlMotivo_ElCampoDiceSuNombre() => ConLaPagina(_ => { }, (marco, _) =>
    {
        Con<ComboBox>(marco, "Motivo").Focus();

        LectorDePantalla.NombreDelEnfocado().ShouldBe("Motivo");
    });

    [Fact]
    public void Teclado_AlRecorrerUnaListaLarga_ElFocoSigueEnUnaFilaALaVista() => ConLaPagina(TrescientosMovimientos, (marco, kardex) =>
    {
        var lista = Con<ListBox>(marco, "Lista");
        Descendientes<Button>(marco).Single(b => b.Content is "Registrar ajuste").Focus();
        Presionar(Key.Tab);
        FilaEnfocada(lista).ShouldBe(kardex.ViewModel.Movimientos[0]);

        Presionar(Key.End);
        FilaEnfocada(lista).ShouldBe(kardex.ViewModel.Movimientos[^1]);
        Presionar(Key.Up);
        FilaEnfocada(lista).ShouldBe(kardex.ViewModel.Movimientos[^2]);
        Presionar(Key.Home);
        FilaEnfocada(lista).ShouldBe(kardex.ViewModel.Movimientos[0]);
    });

    [Fact]
    public void PrecioReal_SeVeEnPesosEnteros() => ConLaPagina(
        kardex => kardex.Inventario.Producto = kardex.Inventario.Producto with { Costo = 52_857.14m },
        (marco, _) => EstanCompletos(Con<Border>(marco, "Tarjeta"), "$ 52.857"));

    [Fact]
    public void LosLectoresDePantalla_OyenElGraficoLosDiasYLosMovimientos() => ConLaPagina(_ => { }, (marco, kardex) =>
    {
        var ventana = Window.GetWindow(marco);
        var pagina = Nombres(ventana, "Marco");
        pagina.ShouldContain("De 15 a 26 unidades; mínimo 6");
        pagina.ShouldContain("Volver a Productos");
        pagina.ShouldContain("Unidades");
        pagina.ShouldContain("Motivo");

        var lista = Nombres(ventana, "Lista");
        lista.ShouldContain("Hoy, martes 22");
        lista.ShouldContain(kardex.ViewModel.Movimientos[0].Lectura);
        lista.ShouldAllBe(n => !n.Contains('{') && !n.Contains("DeKardex"));
    });

    [Fact]
    public void SinMovimientosEnElPeriodo_LoDiceYNoDejaElHuecoDelGrafico() => ConLaPagina(_ => { }, (marco, kardex) =>
    {
        Descendientes<GraficoDeExistencias>(marco).Single().IsVisible.ShouldBeTrue();

        kardex.ViewModel.Fechas.ElegirRango(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 10));
        kardex.ViewModel.Fechas.Hasta = new DateTime(2026, 11, 12);
        AplicacionDePrueba.Esperar();

        Descendientes<GraficoDeExistencias>(marco).Single().IsVisible.ShouldBeFalse();
        Descendientes<TextBlock>(marco).ShouldContain(t => t.IsVisible && t.Text == "No hay movimientos en estas fechas.");
    });

    [Fact]
    public void Ajustar_ConLaListaDeslizada_VuelveArriba() => ConLaPagina(TrescientosMovimientos, (marco, kardex) =>
    {
        var barra = Descendientes<ScrollViewer>(Con<ListBox>(marco, "Lista")).First();
        barra.ScrollToBottom();
        AplicacionDePrueba.Esperar();
        barra.VerticalOffset.ShouldBeGreaterThan(0);

        kardex.ViewModel.Ajuste.Cantidad = "1";
        kardex.ViewModel.Ajuste.Motivo = "Conteo";
        kardex.ViewModel.Ajuste.RegistrarCommand.Execute(null);
        AplicacionDePrueba.Esperar();

        barra.VerticalOffset.ShouldBe(0);
    });

    private static void TrescientosMovimientos(KardexDePrueba kardex)
    {
        kardex.Inventario.Movimientos.Clear();
        kardex.Inventario.Movimientos.AddRange(Enumerable.Range(0, 300).Select(i =>
            De(TipoMovimiento.SalidaVenta, -1, i, KardexDePrueba.Ahora.AddHours(-6 * i), venta: 400 - i)));
    }

    private void ConLaPagina(
        Action<KardexDePrueba> preparar,
        Action<Frame, KardexDePrueba> prueba,
        double ancho = 1018,
        double alto = 662,
        bool ajustar = false) => aplicacion.Ejecutar(() =>
    {
        var kardex = new KardexDePrueba(ajustar);
        preparar(kardex);
        var marco = new Frame
        {
            Name = "Marco", NavigationUIVisibility = NavigationUIVisibility.Hidden, Width = ancho, Height = alto,
        };
        var ventana = new Window { Content = marco, Width = ancho + 40, Height = alto + 60 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            marco.Navigate(new KardexPage(kardex.ViewModel) { Language = XmlLanguage.GetLanguage("es-CO") });
            AplicacionDePrueba.Esperar();
            prueba(marco, kardex);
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

    private static RadioButton Opcion(DependencyObject raiz, string texto) =>
        Descendientes<RadioButton>(raiz).Single(r => Equals(r.Content, texto));

    private static object FilaEnfocada(ListBox lista)
    {
        var fila = Keyboard.FocusedElement.ShouldBeOfType<ListBoxItem>();
        double arriba = fila.TranslatePoint(default, lista).Y;
        arriba.ShouldBeInRange(-1, lista.ActualHeight - fila.ActualHeight + 1);
        return fila.DataContext;
    }

    private static T Con<T>(DependencyObject raiz, string nombre)
        where T : FrameworkElement => Descendientes<T>(raiz).Single(e => e.Name == nombre);

    private static List<string> Nombres(Window ventana, string elemento) =>
        [.. LectorDePantalla.Leer(ventana, elemento).Select(e => e.Nombre).Where(n => n.Length > 0)];
}
