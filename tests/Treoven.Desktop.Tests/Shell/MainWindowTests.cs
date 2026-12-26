using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using Treoven.Desktop.Ajustes;
using Treoven.Desktop.Common;
using Treoven.Desktop.Inicio;
using Treoven.Desktop.Inventario;
using Treoven.Desktop.Productos;
using Treoven.Desktop.Shell;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Tests.Ventas.Vender;
using Treoven.Desktop.Ventas.Vender;
using Microsoft.Extensions.Logging.Abstractions;
using static Treoven.Desktop.Tests.Dobles.ArbolVisual;

namespace Treoven.Desktop.Tests.Shell;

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

    // De cada opción se leen el botón y su texto; el ícono es un símbolo sin letras.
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
        var ventana = new MainWindow(MenuDePrueba(), new PaginasFalsas(), dialogos, vender, new BloqueoDelPrograma());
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

    [Fact]
    public void Cerrar_SuenaUnaVezPorPregunta() => aplicacion.Ejecutar(() =>
    {
        var respuesta = new TaskCompletionSource();
        var dialogos = new DialogosFalsos { Confirmar = false, Respuesta = respuesta.Task };
        var ventana = new MainWindow(MenuDePrueba(), new PaginasFalsas(), dialogos, VenderDePrueba(), new BloqueoDelPrograma());
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            ventana.Close();
            AplicacionDePrueba.Esperar();
            ventana.Close();
            AplicacionDePrueba.Esperar();
            dialogos.PreguntasConSonido.ShouldBe(1);

            respuesta.SetResult();
            AplicacionDePrueba.Esperar();
            ventana.Close();
            AplicacionDePrueba.Esperar();
            dialogos.PreguntasConSonido.ShouldBe(2);
        }
        finally
        {
            respuesta.TrySetResult();
            AplicacionDePrueba.Esperar();
            dialogos.Confirmar = true;
            ventana.Close();
            AplicacionDePrueba.Esperar();
        }
    });

    // La respuesta al lector de pantalla no puede esperar a la persona, o no alcanzaría a leerle la pregunta.
    [Fact]
    public void ElegirConElLectorDePantalla_RespondeAntesDePreguntar() => ConLaVentanaAbierta((ventana, menu, _) =>
    {
        Seleccion(ventana, "Vender").Select();

        menu.PaginaActual.ShouldBe(typeof(InicioPage));
        AplicacionDePrueba.Esperar();
        menu.PaginaActual.ShouldBe(typeof(VenderPage));
    });

    [Fact]
    public void PaginaConAlgoSinGuardar_PreguntaAlSalirYAlCerrar() => aplicacion.Ejecutar(() =>
    {
        var dialogos = new DialogosFalsos { Confirmar = false };
        var menu = MenuDePrueba(dialogos);
        var pagina = new PaginaPendiente { AdvertenciaAlSalir = "Falta anotar el código." };
        var ventana = new MainWindow(
            menu, new PaginasFalsas { Contexto = pagina }, dialogos, VenderDePrueba(), new BloqueoDelPrograma());
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            Elegir(ventana, "Vender");
            dialogos.UltimoMensaje.ShouldBe("Falta anotar el código.");
            dialogos.PreguntasConSonido.ShouldBe(0);
            Marcadas(ventana).ShouldBe(["Inicio"]);

            ventana.Close();
            AplicacionDePrueba.Esperar();
            dialogos.UltimoMensaje.ShouldBe("Falta anotar el código.\n\n¿Seguro que quiere cerrar el programa?");
            ventana.IsVisible.ShouldBeTrue();

            pagina.AdvertenciaAlSalir = null;
            Elegir(ventana, "Vender");
            Marcadas(ventana).ShouldBe(["Vender"]);
        }
        finally
        {
            dialogos.Confirmar = true;
            ventana.Close();
            AplicacionDePrueba.Esperar();
        }
    });

    [Fact]
    public void Bloqueado_NiTeclasNiMenuNiLaXSirven_YAlQuitarloSeSigue() => aplicacion.Ejecutar(() =>
    {
        var menu = MenuDePrueba();
        var bloqueo = new BloqueoDelPrograma();
        var dialogos = new DialogosFalsos();
        var ventana = new MainWindow(menu, new PaginasFalsas(), dialogos, VenderDePrueba(), bloqueo);
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            // Las páginas se suscriben así para atender F12 y el lector de códigos.
            var teclas = new List<Key>();
            ventana.PreviewKeyDown += (_, e) => teclas.Add(e.Key);
            var inicio = Opcion(ventana, "Inicio");
            inicio.Focus().ShouldBeTrue();

            bloqueo.Activar("Restaurando el respaldo…");
            AplicacionDePrueba.Esperar();

            LectorDePantalla.NombreDelEnfocado().ShouldBe("Restaurando el respaldo…");
            Teclado.Presionar(Key.F12);
            Teclado.Presionar(Key.Escape);
            teclas.ShouldBeEmpty();
            Should.Throw<System.Windows.Automation.ElementNotEnabledException>(() => Elegir(ventana, "Vender"));
            menu.PaginaActual.ShouldBe(typeof(InicioPage));
            ventana.Close();
            AplicacionDePrueba.Esperar();
            ventana.IsVisible.ShouldBeTrue();
            dialogos.Preguntas.ShouldBe(0);

            bloqueo.Quitar();
            AplicacionDePrueba.Esperar();

            Keyboard.FocusedElement.ShouldBeSameAs(inicio);
            Teclado.Presionar(Key.F12);
            teclas.ShouldBe([Key.F12]);
            Elegir(ventana, "Vender");
            menu.PaginaActual.ShouldBe(typeof(VenderPage));
        }
        finally
        {
            bloqueo.Quitar();
            ventana.Close();
            AplicacionDePrueba.Esperar();
        }

        ventana.IsVisible.ShouldBeFalse();
    });

    [Fact]
    public void Bloqueado_ElLectorDePantallaLoAnuncia() => aplicacion.Ejecutar(() =>
    {
        var bloqueo = new BloqueoDelPrograma();
        var ventana = new MainWindow(MenuDePrueba(), new PaginasFalsas(), new DialogosFalsos(), VenderDePrueba(), bloqueo);
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            LectorDePantalla.LoQueAvisa(
                    ventana, "Restaurando el respaldo…", () => bloqueo.Activar("Restaurando el respaldo…"))
                .ShouldContain("Restaurando el respaldo…");
        }
        finally
        {
            bloqueo.Quitar();
            ventana.Close();
            AplicacionDePrueba.Esperar();
        }
    });

    private static VenderViewModel VenderDePrueba() => new(
        new VentasFalsas(), new ProductosFalsos(), new ImagenesFalsas(), new VentanasDeCajaFalsas(),
        new RecibosFalsos().ViewModel(), new RegistroFalso<VenderViewModel>());

    private static MainWindowViewModel MenuDePrueba(DialogosFalsos? dialogos = null) => new(
        new MarcaDelNegocio(new ConfiguracionFalsa(), new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance),
        dialogos ?? new DialogosFalsos());

    private void ConLaVentanaAbierta(Action<MainWindow, MainWindowViewModel, PaginasFalsas> prueba) =>
        aplicacion.Ejecutar(() =>
        {
            var menu = MenuDePrueba();
            var paginas = new PaginasFalsas();
            var ventana = new MainWindow(menu, paginas, new DialogosFalsos(), VenderDePrueba(), new BloqueoDelPrograma());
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
        Seleccion(ventana, texto).Select();
        AplicacionDePrueba.Esperar();
    }

    private static ISelectionItemProvider Seleccion(MainWindow ventana, string texto) =>
        (ISelectionItemProvider)UIElementAutomationPeer.CreatePeerForElement(Opcion(ventana, texto))
            .GetPattern(PatternInterface.SelectionItem);

    private static RadioButton Opcion(MainWindow ventana, string texto) =>
        Descendientes<RadioButton>(ventana).Single(o => ((OpcionDeMenu)o.DataContext).Texto == texto);

    private static IEnumerable<string> Marcadas(MainWindow ventana) =>
        Descendientes<RadioButton>(ventana).Where(o => o.IsChecked == true).Select(o => ((OpcionDeMenu)o.DataContext).Texto);

    private sealed class PaginaPendiente : IAvisaAlSalir
    {
        public string? AdvertenciaAlSalir { get; set; }
    }

    private sealed class PaginasFalsas : IServiceProvider
    {
        public List<Type> Pedidas { get; } = [];

        public object? Contexto { get; init; }

        public object GetService(Type serviceType)
        {
            Pedidas.Add(serviceType);
            return new Page { DataContext = Contexto };
        }
    }
}
