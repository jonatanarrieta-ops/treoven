using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using Ledger.Desktop.Ajustes;
using Ledger.Desktop.Common;
using Ledger.Desktop.Inicio;
using Ledger.Desktop.Inventario;
using Ledger.Desktop.Productos;
using Ledger.Desktop.Shell;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Vender;
using Ledger.Desktop.Ventas;
using Ledger.Desktop.Ventas.Vender;
using Microsoft.Extensions.Logging.Abstractions;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;

namespace Ledger.Desktop.Tests.Shell;

[Collection(nameof(AplicacionDePrueba))]
public class MainWindowTests(AplicacionDePrueba aplicacion)
{
    // Un lector de pantalla no hace clic: usa el patrón "Select" del botón de opción.
    [Fact]
    public void Riel_ElegirPorAutomatizacion_NavegaIgualQueElClic() => ConLaVentanaAbierta((ventana, menu, paginas) =>
    {
        Elegir(ventana, "Vender");

        menu.PaginaActual.ShouldBe(typeof(VenderPage));
        Marcadas(ventana).ShouldBe(["Vender"]);

        Elegir(ventana, "Ajustes");

        menu.PaginaActual.ShouldBe(typeof(AjustesPage));
        Marcadas(ventana).ShouldBe(["Ajustes"]);
        paginas.Pedidas.ShouldBe([typeof(InicioPage), typeof(VenderPage), typeof(AjustesPage)]);
    });

    [Fact]
    public void Riel_ElegirLaPaginaActual_NoLaVuelveACrear() => ConLaVentanaAbierta((ventana, _, paginas) =>
    {
        Elegir(ventana, "Inicio");

        paginas.Pedidas.ShouldBe([typeof(InicioPage)]);
        Marcadas(ventana).ShouldBe(["Inicio"]);
    });

    // "Productos" ya está marcada en los movimientos de un producto, y tocarla tiene que volver a la lista.
    [Theory]
    [InlineData("lector")]
    [InlineData("espacio")]
    [InlineData("intro")]
    public void Riel_TocarLaOpcionMarcadaDesdeUnaPaginaInterior_Vuelve(string como) => ConLaVentanaAbierta((ventana, menu, paginas) =>
    {
        menu.IrA(typeof(KardexPage));
        AplicacionDePrueba.Esperar();
        Marcadas(ventana).ShouldBe(["Productos"]);

        if (como == "lector")
        {
            Elegir(ventana, "Productos");
        }
        else
        {
            Opcion(ventana, "Productos").Focus().ShouldBeTrue();
            Teclado.Presionar(como == "intro" ? Key.Enter : Key.Space);
            AplicacionDePrueba.Esperar();
        }

        paginas.Pedidas.ShouldBe([typeof(InicioPage), typeof(KardexPage), typeof(ProductosPage)]);
        Marcadas(ventana).ShouldBe(["Productos"]);
    });

    // De cada opción se leen el botón y su texto; el ícono es un símbolo de su fuente, sin letras.
    [Fact]
    public void Riel_LosLectoresDePantallaLeenSoloElTexto() => ConLaVentanaAbierta((ventana, menu, _) =>
        LectorDePantalla.Leer(ventana, "Menu").Select(e => e.Nombre).Where(n => n.Any(char.IsLetter))
            .ShouldBe(menu.Opciones.SelectMany(o => new[] { o.Texto, o.Texto })));

    [Fact]
    public void Riel_ElEmblemaDiceElNombreDelNegocio() => ConLaVentanaAbierta((ventana, menu, _) =>
        Descendientes<EmblemaDelNegocio>(ventana).ShouldHaveSingleItem().ToolTip.ShouldBe(menu.Marca.Nombre));

    // Cambiar el tema de Windows vuelve a lanzar Loaded: crear otra página perdería, por ejemplo, una venta a medias.
    [Fact]
    public void Loaded_OtraVez_ConservaLaPagina() => ConLaVentanaAbierta((ventana, _, paginas) =>
    {
        ventana.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
        AplicacionDePrueba.Esperar();

        paginas.Pedidas.ShouldBe([typeof(InicioPage)]);
    });

    [Fact]
    public void Cerrar_ConUnaVentaSinCobrar_AvisaQueSePierdeYSePuedeSeguir() => aplicacion.Ejecutar(() =>
    {
        var vender = VenderDePrueba();
        var dialogos = new DialogosFalsos { Confirmar = false };
        var ventana = new MainWindow(MenuDePrueba(), new PaginasFalsas(), dialogos, vender);
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            ventana.Close();
            AplicacionDePrueba.Esperar();
            dialogos.UltimoMensaje.ShouldBe("¿Seguro que quiere cerrar el programa?");

            vender.CargarAsync().GetAwaiter().GetResult();
            vender.AgregarCommand.Execute(vender.Productos[0]);
            ventana.Close();
            AplicacionDePrueba.Esperar();

            dialogos.UltimoMensaje.ShouldBe($"{vender.AdvertenciaAlCerrar}\n\n¿Seguro que quiere cerrar el programa?");
            ventana.IsVisible.ShouldBeTrue();
        }
        finally
        {
            dialogos.Confirmar = true;
            ventana.Close();
            AplicacionDePrueba.Esperar();
        }
    });

    private static VenderViewModel VenderDePrueba() => new(
        new VentasFalsas(), new ProductosFalsos(), new ImagenesFalsas(), new VentanasDeCajaFalsas(),
        new RecibosFalsos().ViewModel(), new RegistroFalso<VenderViewModel>());

    private static MainWindowViewModel MenuDePrueba() =>
        new(new MarcaDelNegocio(new ConfiguracionFalsa(), new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance));

    private void ConLaVentanaAbierta(Action<MainWindow, MainWindowViewModel, PaginasFalsas> prueba) =>
        aplicacion.Ejecutar(() =>
        {
            var menu = MenuDePrueba();
            var paginas = new PaginasFalsas();
            var ventana = new MainWindow(menu, paginas, new DialogosFalsos(), VenderDePrueba());
            AplicacionDePrueba.Mostrar(ventana);
            try
            {
                prueba(ventana, menu, paginas);
            }
            finally
            {
                ventana.Close();
                AplicacionDePrueba.Esperar();
            }
        });

    private static void Elegir(MainWindow ventana, string texto)
    {
        var automatizacion = UIElementAutomationPeer.CreatePeerForElement(Opcion(ventana, texto));
        ((ISelectionItemProvider)automatizacion.GetPattern(PatternInterface.SelectionItem)).Select();
        AplicacionDePrueba.Esperar();
    }

    private static RadioButton Opcion(MainWindow ventana, string texto) =>
        Descendientes<RadioButton>(ventana).Single(o => ((OpcionDeMenu)o.DataContext).Texto == texto);

    private static IEnumerable<string> Marcadas(MainWindow ventana) =>
        Descendientes<RadioButton>(ventana).Where(o => o.IsChecked == true).Select(o => ((OpcionDeMenu)o.DataContext).Texto);

    // Entrega una página vacía por cada una que se pida y recuerda cuáles fueron.
    private sealed class PaginasFalsas : IServiceProvider
    {
        public List<Type> Pedidas { get; } = [];

        public object GetService(Type serviceType)
        {
            Pedidas.Add(serviceType);
            return new Page();
        }
    }
}
