using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Vender;

namespace Ledger.Desktop.Tests.Ventas.Vender;

[Collection(nameof(AplicacionDePrueba))]
public sealed class VenderPageTests(AplicacionDePrueba aplicacion)
{
    private readonly VentasFalsas _ventas = new();
    private readonly ProductosFalsos _productos = new();

    // Las dos páginas conviven un momento en la ventana: si compartieran un grupo de opciones, una le cambiaría el
    // crédito a la otra sin fin.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IrAOtraPantallaYVolver_ConservaTodaLaVenta(bool credito) => ConLaPagina((marco, vm) =>
    {
        vm.AgregarCommand.Execute(vm.Productos[1]);
        vm.Cobro.EsCredito = credito;
        vm.Cobro.Cliente = "Laura";
        vm.Cobro.Abono = "5.000";
        vm.Cobro.CanalSeleccionado = vm.Cobro.Canales[1];
        vm.Cobro.MetodoSeleccionado = vm.Cobro.MetodosPago[1];
        vm.Categorias[2].EsElegida = true;
        AplicacionDePrueba.Esperar();

        Ir(marco, new Page());
        Ir(marco, new VenderPage(vm));

        vm.Carrito.Lineas.ShouldHaveSingleItem().Cantidad.ShouldBe(1);
        vm.Cobro.EsCredito.ShouldBe(credito);
        vm.Cobro.Cliente.ShouldBe("Laura");
        vm.Cobro.Contacto.ShouldBe("3001234567");
        vm.Cobro.Abono.ShouldBe("5.000");
        vm.Cobro.CanalSeleccionado!.Nombre.ShouldBe("WhatsApp");
        vm.Cobro.MetodoSeleccionado!.Nombre.ShouldBe("Transferencia");
        vm.Categorias.Single(c => c.EsElegida).Nombre.ShouldBe("Termos");
        Descendientes<RadioButton>(marco).Where(r => r.IsChecked == true).Select(r => r.Content)
            .ShouldBe(["Termos", credito ? "A crédito" : "De contado"]);
        Descendientes<ComboBox>(marco).Single(c => c.IsEditable).Text.ShouldBe("Laura");
    });

    [Fact]
    public void AlSalir_LaPaginaSeSuelta() => ConLaPagina((marco, vm) =>
    {
        var pagina = Visitar(marco, vm);

        // Con el equipo ocupado, WPF aplaza dos segundos la medida de un campo de texto, y ese reloj retiene la página.
        var espera = Stopwatch.StartNew();
        while (pagina.IsAlive && espera.Elapsed < TimeSpan.FromSeconds(10))
        {
            AplicacionDePrueba.Esperar();
            Thread.Sleep(20);
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        pagina.IsAlive.ShouldBeFalse();
    });

    [Fact]
    public void F2_LlevaAlBuscadorYSeleccionaLoEscrito() => ConLaPagina((marco, vm) =>
    {
        vm.Texto = "li";
        AplicacionDePrueba.Esperar();
        Fichas(marco)[0].Focus();
        var buscador = Descendientes<TextBox>(marco).Single(t => t.Name == "Buscador");
        buscador.IsKeyboardFocused.ShouldBeFalse();

        Presionar(marco, Key.F2);

        buscador.IsKeyboardFocused.ShouldBeTrue();
        buscador.SelectedText.ShouldBe("li");
    });

    [Fact]
    public void F12_DesdeOtraPantalla_NoCobra() => ConLaPagina((marco, vm) =>
    {
        vm.AgregarCommand.Execute(vm.Productos[0]);
        Ir(marco, new Page());

        Presionar(marco, Key.F12);

        _ventas.Llamadas.ShouldBe(0);
    });

    [Fact]
    public void F12_ConElCursorEnElPrecio_CobraLoQueSeVe() => ConLaPagina((marco, vm) =>
    {
        vm.AgregarCommand.Execute(vm.Productos[0]);
        AplicacionDePrueba.Esperar();

        CampoDePrecio(marco).Text = "40.000";
        Presionar(marco, Key.F12);

        _ventas.Registrada!.Lineas.Single().PrecioUnitario.ShouldBe(40_000m);
    });

    [Fact]
    public void F12_ConElPrecioMalEscrito_AvisaYNoCobra() => ConLaPagina((marco, vm) =>
    {
        vm.AgregarCommand.Execute(vm.Productos[0]);
        AplicacionDePrueba.Esperar();

        CampoDePrecio(marco).Text = "4o.000";
        Presionar(marco, Key.F12);

        _ventas.Llamadas.ShouldBe(0);
        vm.Aviso.EstaVisible.ShouldBeTrue();
    });

    [Fact]
    public void F12_DosVecesMientrasSeGuarda_RegistraUnaSolaVenta() => ConLaPagina((marco, vm) =>
    {
        var guardado = new TaskCompletionSource();
        _ventas.Registro = guardado.Task;
        vm.AgregarCommand.Execute(vm.Productos[0]);

        Presionar(marco, Key.F12);
        Presionar(marco, Key.F12);
        guardado.SetResult();
        AplicacionDePrueba.Esperar();

        _ventas.Llamadas.ShouldBe(1);
        vm.Carrito.Lineas.ShouldBeEmpty();
        vm.Aviso.Mensaje.ShouldBe("Venta N° 7 registrada.");
    });

    [Fact]
    public void F12_MientrasSeVuelveALeer_NoRepiteLaVentaNiTapaElAviso() => ConLaPagina((marco, vm) =>
    {
        var lectura = new TaskCompletionSource();
        vm.AgregarCommand.Execute(vm.Productos[0]);
        _ventas.Lectura = lectura.Task;

        Presionar(marco, Key.F12);
        Presionar(marco, Key.F12);
        lectura.SetResult();
        AplicacionDePrueba.Esperar();
        Presionar(marco, Key.F12);

        _ventas.Llamadas.ShouldBe(1);
        vm.Aviso.EstaVisible.ShouldBeTrue();
        vm.Aviso.Mensaje.ShouldBe("Venta N° 7 registrada.");
    });

    [Fact]
    public void Linea_LaCantidadYElPrecioCabenCompletos() => ConLaPagina((marco, vm) =>
    {
        vm.AgregarCommand.Execute(vm.Productos[0]);
        AplicacionDePrueba.Esperar();
        var campos = Descendientes<TextBox>(marco).Where(t => t.DataContext is LineaEnVenta).ToList();
        campos.Count.ShouldBe(2);

        foreach (var (campo, texto) in new[] { (CampoDePrecio(marco), "1.250.000"), (campos.Single(c => c.Text == "1"), "1250") })
        {
            campo.Text = texto;
            AplicacionDePrueba.Esperar();

            campo.ViewportWidth.ShouldBeGreaterThan(0);
            campo.ExtentWidth.ShouldBeLessThanOrEqualTo(campo.ViewportWidth, texto);
        }
    });

    [Fact]
    public void EscribirDesdeUnaFicha_ReemplazaLaBusquedaSeleccionada() => ConLaPagina((marco, vm) =>
    {
        var buscador = Descendientes<TextBox>(marco).Single(t => t.Name == "Buscador");
        buscador.Text = "li";
        buscador.SelectAll();
        AplicacionDePrueba.Esperar();
        Fichas(marco)[0].Focus();
        Keyboard.FocusedElement.ShouldBeOfType<Button>();

        Escribir(marco, "7");
        vm.Texto.ShouldBe("7");

        Fichas(marco).ShouldBeEmpty();
        buscador.Text = "li";
        AplicacionDePrueba.Esperar();
        Fichas(marco)[0].Focus();
        Escribir(marco, "b");
        vm.Texto.ShouldBe("lib");
    });

    [Fact]
    public void ActivarLaMismaFicha_DosVeces_SumaDosUnidades() => ConLaPagina((marco, vm) =>
    {
        var ficha = (IInvokeProvider)UIElementAutomationPeer.CreatePeerForElement(Fichas(marco)[0]).GetPattern(PatternInterface.Invoke);

        ficha.Invoke();
        AplicacionDePrueba.Esperar();
        ficha.Invoke();
        AplicacionDePrueba.Esperar();

        vm.Carrito.Lineas.ShouldHaveSingleItem().Cantidad.ShouldBe(2);
    });

    [Fact]
    public void Vitrina_DespuesDeBuscar_LosLectoresDePantallaVenLasFichas() => ConLaPagina((marco, vm) =>
    {
        var ventana = Window.GetWindow(marco);
        AutomationProperties.SetAutomationId(Descendientes<ListaDeFichas>(marco).Single(), "Fichas");
        LectorDePantalla.Leer(ventana, "Fichas").ShouldNotBeEmpty();

        vm.Texto = "termo";
        AplicacionDePrueba.Esperar();
        vm.Texto = "";
        AplicacionDePrueba.Esperar();

        var leido = LectorDePantalla.Leer(ventana, "Fichas");
        leido.Where(e => e.EsBoton && e.SeVe).Select(e => e.Nombre)
            .ShouldBe(["Libreta larga, $ 48.000, 3 disponibles", "Termo nylon, $ 18.000, 5 disponibles"]);
        leido.ShouldAllBe(e => !e.Nombre.Contains("ProductoResumen"));
    });

    [Fact]
    public void VentaEnCurso_LosLectoresDePantallaVenLosBotonesDeCadaLinea() => ConLaPagina((marco, vm) =>
    {
        var ventana = Window.GetWindow(marco);
        vm.AgregarCommand.Execute(vm.Productos[0]);
        AplicacionDePrueba.Esperar();
        LectorDePantalla.Leer(ventana, "Lineas").ShouldNotBeEmpty();

        vm.Carrito.VaciarCommand.Execute(null);
        AplicacionDePrueba.Esperar();
        vm.AgregarCommand.Execute(vm.Productos[1]);
        vm.AgregarCommand.Execute(vm.Productos[0]);
        AplicacionDePrueba.Esperar();

        var leido = LectorDePantalla.Leer(ventana, "Lineas");
        leido.Where(e => e.EsBoton && e.SeVe && e.Nombre.StartsWith("Quitar", StringComparison.Ordinal)).Select(e => e.Nombre)
            .ShouldBe(["Quitar Termo nylon", "Quitar Libreta larga"]);
        leido.ShouldAllBe(e => !e.Nombre.Contains("LineaEnVenta"));
    });

    [Fact]
    public void Categorias_LosLectoresDePantallaLeenSoloSuNombre() => ConLaPagina((marco, vm) =>
    {
        var leido = LectorDePantalla.Leer(Window.GetWindow(marco), "Filtros");

        leido.Select(e => e.Nombre).Distinct().ShouldBe(vm.Categorias.Select(c => c.Nombre));
    });

    [Fact]
    public void Vitrina_ConMilesDeProductos_SoloDibujaLosQueSeVenYTodosDelMismoAncho()
    {
        _productos.Todos.Clear();
        _productos.Todos.AddRange(Enumerable.Range(0, 2000).Select(i => new ProductoResumen(
            Guid.CreateVersion7(), null, i % 2 == 0 ? $"Corto {i}" : $"Camiseta manga larga con un nombre que no cabe en la ficha {i}",
            null, 1m, 1_250_000m, 3, null, null, true)));

        ConLaPagina((marco, _) =>
        {
            var fichas = Fichas(marco);

            fichas.Count.ShouldBeInRange(4, 60);
            fichas.Select(f => Math.Round(f.ActualWidth)).Distinct().ShouldHaveSingleItem();
            fichas.Select(f => Descendientes<FotoDeProducto>(f).Single().FontSize).Distinct().ShouldBe([20]);
        });
    }

    private void ConLaPagina(Action<Frame, VenderViewModel> prueba) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var vm = new VenderViewModel(_ventas, _productos, new ImagenesFalsas());
        var marco = new Frame { NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden };
        var ventana = new Window { Content = marco, Width = 1016, Height = 660 };
        marco.Navigated += (_, _) =>
        {
            while (marco.CanGoBack)
            {
                marco.RemoveBackEntry();
            }
        };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            Ir(marco, new VenderPage(vm));
            prueba(marco, vm);
        }
        finally
        {
            ventana.Close();
        }
    });

    private static void Ir(Frame marco, Page pagina)
    {
        marco.Navigate(pagina);
        AplicacionDePrueba.Esperar();
    }

    // Aparte, para que ninguna variable de la prueba mantenga viva la página.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference Visitar(Frame marco, VenderViewModel vm)
    {
        var pagina = new VenderPage(vm);
        Ir(marco, pagina);
        Ir(marco, new Page());

        // WPF recuerda el último campo de texto que tuvo el foco, y con él su página: que sea el de otra.
        Ir(marco, new VenderPage(vm));
        Ir(marco, new Page());
        return new WeakReference(pagina);
    }

    private static void Presionar(Frame marco, Key tecla)
    {
        marco.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(marco)!, 0, tecla)
        {
            RoutedEvent = Keyboard.PreviewKeyDownEvent,
        });
        AplicacionDePrueba.Esperar();
    }

    private static void Escribir(Frame marco, string texto)
    {
        marco.RaiseEvent(new TextCompositionEventArgs(
            Keyboard.PrimaryDevice, new TextComposition(InputManager.Current, marco, texto))
        {
            RoutedEvent = TextCompositionManager.PreviewTextInputEvent,
        });
        AplicacionDePrueba.Esperar();
    }

    private static TextBox CampoDePrecio(Frame marco) =>
        Descendientes<TextBox>(marco).Single(t => t.DataContext is LineaEnVenta l && t.Text == l.TextoPrecio);

    private static List<Button> Fichas(Frame marco) =>
        [.. Descendientes<Button>(marco).Where(b => b.DataContext is ProductoEnVitrina)];

    private static IEnumerable<T> Descendientes<T>(DependencyObject raiz) =>
        Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(raiz))
            .Select(i => VisualTreeHelper.GetChild(raiz, i))
            .SelectMany(h => h is T encontrado ? [encontrado] : Descendientes<T>(h));
}
