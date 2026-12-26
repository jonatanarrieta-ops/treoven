using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using Treoven.Application.Inventario;
using Treoven.Desktop.Common;
using Treoven.Desktop.Productos;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Domain.Inventario;
using static Treoven.Desktop.Tests.Dobles.ArbolVisual;
using static Treoven.Desktop.Tests.Dobles.TamanoDePagina;
using static Treoven.Desktop.Tests.Dobles.TextosDibujados;
using static Treoven.Desktop.Tests.Productos.BodegaDePrueba;
using static Treoven.Desktop.Tests.Productos.MovimientosFalsos;

namespace Treoven.Desktop.Tests.Productos;

[Collection(nameof(AplicacionDePrueba))]
public sealed class ProductosPageTests(AplicacionDePrueba aplicacion)
{
    private const string NombreLargo = "Chaqueta de cuero legítimo forrada en lana de oveja con capucha desmontable";

    [Fact]
    public void LaLista_ConDoscientosProductos_SoloDibujaLosQueSeVen() => ConLaPagina(DoscientosProductos, (marco, bodega) =>
    {
        bodega.ViewModel.Filas.Count.ShouldBe(200);
        Descendientes<ListBoxItem>(marco).Count().ShouldBeInRange(1, 59);
    });

    [Theory]
    [InlineData(AnchoChico, AltoChico, false)]
    [InlineData(AnchoGrande, AltoGrande, true)]
    public void Fila_ConPrecioDeMillones_NoCortaCifras_YAngostaEscondeLaUltimaVenta(double ancho, double alto, bool conUltimaVenta) =>
        ConLaPagina(
            bodega => bodega.Agregar(Producto(
                NombreLargo, "Chaquetas", "CHA-0001", stock: 1_250, minimo: 5, costo: 9_500_000m, precio: 12_500_000m, diasSinVender: 74, quieto: true)),
            (marco, _) =>
            {
                var fila = Descendientes<ListBoxItem>(marco).Single();
                var textos = Descendientes<TextBlock>(fila).Where(t => t.IsVisible).ToList();

                EstanCompletos(fila, "$ 12.500.000", "1.250", "24 %");

                textos.Single(t => t.Text == NombreLargo).ActualWidth.ShouldBeGreaterThan(90);
                textos.Any(t => t.Text == "Hace 74 días").ShouldBe(conUltimaVenta);
                if (conUltimaVenta)
                {
                    EstanCompletos(fila, "Hace 74 días");
                }
            },
            ancho,
            alto);

    [Theory]
    [InlineData(AnchoChico, AltoChico)]
    [InlineData(AnchoGrande, AltoGrande)]
    public void Ficha_ConPreciosDeMillones_NoCortaCifras_YLosBotonesSeVen(double ancho, double alto) => ConLaPagina(
        bodega =>
        {
            bodega.Agregar(Producto(NombreLargo, "Chaquetas", "CHA-0001", minimo: 5, costo: 9_499_999.5m, precio: 12_500_000m));
            bodega.Inventario.AlConsultar = _ => TresMovimientos();
        },
        (marco, _) =>
        {
            Lista(marco).SelectedIndex = 0;
            AplicacionDePrueba.Esperar();

            var panel = Descendientes<PanelDeProducto>(marco).Single();
            var textos = Descendientes<TextBlock>(panel).ToList();
            EstanCompletos(panel, "$ 9.500.000", "$ 12.500.000", "24 %", "−2 · quedan 1.250", "Editar", "Ajustar stock");
            foreach (var boton in textos.Where(t => t.Text is "Editar" or "Ajustar stock"))
            {
                boton.TranslatePoint(new Point(0, boton.ActualHeight), panel).Y.ShouldBeLessThan(panel.ActualHeight);
            }
        },
        ancho,
        alto);

    // A 900 x 600, "Precio de venta" no cabe en un tercio de la ficha y toma un poco más que las otras dos.
    [Theory]
    [InlineData(AnchoChico, AltoChico, 40_000, 1, false)]
    [InlineData(AnchoGrande, AltoGrande, 40_000, 1, true)]
    [InlineData(AnchoGrande, AltoGrande, 12_500_000, 1, false)]
    [InlineData(AnchoChico, AltoChico, 12_500_000, 2, false)]
    public void Ficha_LasTresCifrasLlenanElAncho(double ancho, double alto, int precio, int lineas, bool iguales) => ConLaPagina(
        bodega => bodega.Agregar(Producto("Bota", costo: precio * 0.76m, precio: precio)),
        (marco, _) =>
        {
            Lista(marco).SelectedIndex = 0;
            AplicacionDePrueba.Esperar();

            var fila = Descendientes<FilaDeCifras>(marco).Single();
            var cuadros = fila.Children.Cast<FrameworkElement>().ToList();
            var porLinea = cuadros.GroupBy(c => c.TranslatePoint(default, fila).Y).ToList();
            porLinea.Count.ShouldBe(lineas);
            foreach (var linea in porLinea)
            {
                linea.First().TranslatePoint(default, fila).X.ShouldBe(0, 0.5);
                linea.Last().TranslatePoint(new Point(linea.Last().ActualWidth, 0), fila).X.ShouldBe(fila.ActualWidth, 0.5);
            }

            if (iguales)
            {
                cuadros.Max(c => c.ActualWidth).ShouldBe(cuadros.Min(c => c.ActualWidth), 0.5);
            }
        },
        ancho,
        alto);

    [Fact]
    public void Fila_SinPrecioDeVenta_MuestraUnaRayaRoja() => ConLaPagina(
        bodega =>
        {
            bodega.Agregar(Producto("Con precio en cero", precio: 0m));
            bodega.Agregar(Producto("Regalo", costo: 0m, precio: 0m));
        },
        (marco, _) =>
        {
            var raya = Descendientes<TextBlock>(Lista(marco)).Where(t => t.IsVisible && t.Text == "—").ShouldHaveSingleItem();
            raya.Foreground.ShouldBe(raya.FindResource("TonoPeligroIcono"));
        });

    [Theory]
    [InlineData(AnchoChico, AltoChico)]
    [InlineData(AnchoGrande, AltoGrande)]
    public void MasVendidos_LaFilaDiceLasVendidasCompletas(double ancho, double alto) => ConLaPagina(
        bodega => bodega.Agregar(Producto("Bota", codigo: "7701234567890-AZUL-TALLA-42", vendidas: 1_250)),
        (marco, bodega) =>
        {
            bodega.ViewModel.Ordenes[1].EsElegida = true;
            AplicacionDePrueba.Esperar();

            EstanCompletos(Descendientes<ListBoxItem>(marco).Single(), " · 1.250 vendidas");
        },
        ancho,
        alto);

    [Fact]
    public void MostrarInactivos_SeEscondeConOtroAviso() => ConLaPagina(DoscientosProductos, (marco, bodega) =>
    {
        var pildora = Descendientes<CheckBox>(marco).Single(c => Equals(c.Content, "Mostrar inactivos"));
        pildora.IsVisible.ShouldBeTrue();

        bodega.ViewModel.Avisos[1].EsElegida = true;
        AplicacionDePrueba.Esperar();
        pildora.IsVisible.ShouldBeFalse();
    });

    [Fact]
    public void VolverALaPantalla_ConservaElFiltroYElElegidoQuedaALaVista() => ConLaPagina(DoscientosProductos, (marco, bodega) =>
    {
        var vm = bodega.ViewModel;
        vm.Texto = "producto";
        vm.FilaSeleccionada = vm.Filas[150];
        var elegido = vm.FilaSeleccionada.Producto.Id;

        marco.Navigate(new Page());
        AplicacionDePrueba.Esperar();
        bodega.Ficha.Id.ShouldBe(elegido);
        marco.Navigate(new ProductosPage(vm));
        AplicacionDePrueba.Esperar();

        Descendientes<TextBox>(marco).Single(t => t.Name == "Buscador").Text.ShouldBe("producto");
        var fila = Descendientes<ListBoxItem>(marco).Single(f => f.IsSelected);
        ((FilaDeBodega)fila.DataContext).Producto.Id.ShouldBe(elegido);
        fila.TranslatePoint(default, Lista(marco)).Y.ShouldBeInRange(-1, Lista(marco).ActualHeight - fila.ActualHeight + 1);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Filtrar_ConLaListaDeslizada_VuelveArribaConElEncabezadoALaVista(bool conElPrimeroElegido) =>
        ConLaPagina(DoscientosProductos, (marco, bodega) =>
        {
            var vm = bodega.ViewModel;
            vm.FilaSeleccionada = conElPrimeroElegido ? vm.Filas[0] : vm.Filas[^1];
            AplicacionDePrueba.Esperar();
            var barra = Descendientes<ScrollViewer>(Lista(marco)).First();
            barra.ScrollToBottom();
            AplicacionDePrueba.Esperar();
            barra.VerticalOffset.ShouldBeGreaterThan(0);

            vm.Texto = "producto 0";
            AplicacionDePrueba.Esperar();

            barra.VerticalOffset.ShouldBe(0);
        });

    [Fact]
    public void AlAbrir_NoEligeNinguno() => ConLaPagina(DoscientosProductos, (marco, bodega) =>
    {
        marco.Navigate(new ProductosPage(bodega.ViewModel));
        AplicacionDePrueba.Esperar();

        Lista(marco).SelectedItem.ShouldBeNull();
        bodega.Ficha.HayProducto.ShouldBeFalse();
    });

    [Fact]
    public void Teclado_F2Busca_YTabEntraUnaVezACadaLista() => ConLaPagina(DoscientosProductos, (marco, bodega) =>
    {
        bodega.ViewModel.FilaSeleccionada = bodega.ViewModel.Filas[0];
        AplicacionDePrueba.Esperar();
        Descendientes<RadioButton>(marco).First().Focus();

        Presionar(Key.F2);
        ((FrameworkElement)Keyboard.FocusedElement).Name.ShouldBe("Buscador");

        Presionar(Key.Tab);
        ((RadioButton)Keyboard.FocusedElement).Content.ShouldBe("Por categoría");
        Presionar(Key.Tab);
        Keyboard.FocusedElement.ShouldBeOfType<ListBoxItem>().IsSelected.ShouldBeTrue();

        Presionar(Key.Down);
        bodega.Ficha.Id.ShouldBe(bodega.ViewModel.Filas[1].Producto.Id);

        Presionar(Key.Tab);
        Descendientes<PanelDeProducto>(marco).Single().IsKeyboardFocusWithin.ShouldBeTrue();
    });

    [Fact]
    public void LosLectoresDePantalla_OyenAvisosGruposYProductos() => ConLaPagina(
        bodega =>
        {
            bodega.Agregar(Producto("Bota", "Zapatos", stock: 0));
            bodega.Inventario.AlConsultar = _ => TresMovimientos();
        },
        (marco, bodega) =>
        {
            var ventana = Window.GetWindow(marco);
            Nombres(ventana, "Avisos").ShouldBeSubsetOf(
                ["Todos: 1", "Todos", "Por reponer: 1", "Por reponer", "Sin vender en 60 días: 0", "Sin vender en 60 días", "Ganan menos del 25 %: 0", "Ganan menos del 25 %", "0", "1"]);
            Nombres(ventana, "Avisos").ShouldContain("Por reponer: 1");

            var lista = Nombres(ventana, "Lista");
            lista.ShouldContain("Zapatos");
            lista.ShouldContain(bodega.ViewModel.Filas[0].Lectura);
            lista.ShouldAllBe(n => !n.Contains('{') && !n.Contains("FilaDeBodega"));

            Lista(marco).SelectedIndex = 0;
            AplicacionDePrueba.Esperar();
            Nombres(ventana, "Movimientos").ShouldContain("Venta a Carolina Ríos");
        });

    [Fact]
    public void TocarUnAviso_FiltraYDejaSoloEseMarcado() => ConLaPagina(
        bodega =>
        {
            bodega.Agregar(Producto("Bota", stock: 0));
            bodega.Agregar(Producto("Gorra"));
        },
        (marco, bodega) =>
        {
            var avisos = Descendientes<RadioButton>(marco).Where(r => r.DataContext is OpcionDeFiltro<AvisoDeBodega>).ToList();

            avisos[1].IsChecked = true;
            AplicacionDePrueba.Esperar();

            avisos.Select(a => a.IsChecked).ShouldBe([false, true, false, false]);
            bodega.ViewModel.Filas.Select(f => f.Producto.Nombre).ShouldBe(["Bota"]);
        });

    [Fact]
    public void SinProductos_InvitaACrearElPrimeroConUnSoloBoton() => ConLaPagina(_ => { }, (marco, bodega) =>
    {
        Textos(marco).ShouldContain("Todavía no hay productos.");
        Descendientes<Button>(marco).Where(b => b.IsVisible && Equals(b.Content, "Nuevo producto")).ShouldHaveSingleItem();

        bodega.Agregar(Producto("Bota"));
        bodega.ViewModel.CargarAsync();
        bodega.ViewModel.Texto = "zzz";
        AplicacionDePrueba.Esperar();

        Textos(marco).ShouldNotContain("Todavía no hay productos.");
        Textos(marco).ShouldContain("No hay productos con estos filtros.");
    });

    [Theory]
    [InlineData(AnchoChico, AltoChico)]
    [InlineData(AnchoGrande, AltoGrande)]
    public void Encabezado_ConCifrasGrandes_NoSeCorta(double ancho, double alto) => ConLaPagina(
        bodega => bodega.Agregar(Producto("Bota", "Zapatos", stock: 1_250, costo: 1_000_000m)),
        (marco, _) => EstanCompletos(marco, "Inventario a precio real $ 1.250.000.000 · 1.250 unidades", "$ 1.250.000.000"),
        ancho,
        alto);

    [Theory]
    [InlineData(AnchoChico, AltoChico)]
    [InlineData(AnchoGrande, AltoGrande)]
    public void Encabezado_ConInactivos_SeLeeCompleto(double ancho, double alto) => ConLaPagina(
        bodega => bodega.Productos.Bodega.AddRange(
            [Producto("Bota", stock: 1_250, costo: 12_500_000m), Producto("Gorra", stock: 1_250, costo: 12_500_000m, activo: false)]),
        (marco, bodega) => SeLeeEntero(marco, Descendientes<TextBlock>(marco).Single(t => t.Text == bodega.ViewModel.Resumen)),
        ancho,
        alto);

    private static void DoscientosProductos(BodegaDePrueba bodega)
    {
        foreach (int i in Enumerable.Range(0, 200))
        {
            bodega.Agregar(Producto($"Producto {i:000}", $"Categoría {i / 25}"));
        }
    }

    private static Task<IReadOnlyList<MovimientoDeKardex>> TresMovimientos() => Task.FromResult<IReadOnlyList<MovimientoDeKardex>>(
    [
        Movimiento(TipoMovimiento.SalidaVenta, -2, 1_250, Hoy, "Carolina Ríos"),
        Movimiento(TipoMovimiento.AjustePositivo, 2, 1_252, Hoy, motivo: "Conteo"),
        Movimiento(TipoMovimiento.EntradaCompra, 1_250, 1_250, Hoy.AddDays(-20), "Textiles del Norte"),
    ]);

    private void ConLaPagina(
        Action<BodegaDePrueba> preparar, Action<Frame, BodegaDePrueba> prueba, double ancho = AnchoGrande, double alto = AltoGrande) => aplicacion.Ejecutar(() =>
    {
        var bodega = new BodegaDePrueba();
        preparar(bodega);
        var marco = new Frame { NavigationUIVisibility = NavigationUIVisibility.Hidden, Width = ancho, Height = alto };
        var ventana = new Window { Content = marco, Width = ancho + 40, Height = alto + 60 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            marco.Navigate(new ProductosPage(bodega.ViewModel));
            AplicacionDePrueba.Esperar();
            prueba(marco, bodega);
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

    private static List<string> Nombres(Window ventana, string elemento) =>
        [.. LectorDePantalla.Leer(ventana, elemento).Select(e => e.Nombre).Where(n => n.Length > 0)];

    private static IEnumerable<string> Textos(Frame marco) =>
        Descendientes<TextBlock>(marco).Where(t => t.IsVisible).Select(t => t.Text);

    private static ListBox Lista(Frame marco) => Descendientes<ListBox>(marco).Single(l => l.Name == "Lista");
}
