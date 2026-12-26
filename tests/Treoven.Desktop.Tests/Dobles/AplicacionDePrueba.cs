using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Treoven.Desktop.Common;
using Treoven.Desktop.Tema;
using Treoven.Domain.Configuracion;
using Microsoft.Extensions.Logging.Abstractions;
using Wpf.Ui.Appearance;
using Wpf.Ui.Markup;

namespace Treoven.Desktop.Tests.Dobles;

// Mientras exista la Application, las demás pruebas verían Application.Current: las que la usan corren solas.
[CollectionDefinition(nameof(AplicacionDePrueba), DisableParallelization = true)]
public sealed class PruebasConAplicacion : ICollectionFixture<AplicacionDePrueba>;

// WPF admite una sola Application por proceso.
public sealed class AplicacionDePrueba : IDisposable
{
    private static readonly TimeSpan Limite = TimeSpan.FromMinutes(1);

    private readonly Thread _hilo;
    private Dispatcher _interfaz = null!;

    public AplicacionDePrueba()
    {
        using var lista = new ManualResetEventSlim();
        _hilo = new Thread(() =>
        {
            _interfaz = Dispatcher.CurrentDispatcher;
            lista.Set();
            Dispatcher.Run();
        })
        {
            IsBackground = true,
        };
        _hilo.SetApartmentState(ApartmentState.STA);
        _hilo.Start();
        lista.Wait(Limite).ShouldBeTrue("El hilo de la interfaz no empezó.");
        Ejecutar(CrearAplicacion);
    }

    // Las ventanas buscan su ícono en el ensamblado principal, que aquí sería el de las pruebas. WPF lo averigua una sola
    // vez, la primera que alguien lo necesita: por eso se hace al cargar las pruebas.
    [ModuleInitializer]
    internal static void BuscarLosRecursosEnTreoven()
    {
        var pruebas = Assembly.GetEntryAssembly();
        Assembly.SetEntryAssembly(typeof(App).Assembly);
        System.Windows.Application.ResourceAssembly.ShouldBe(typeof(App).Assembly);
        Assembly.SetEntryAssembly(pruebas);
    }

    public void Ejecutar(Action prueba)
    {
        Exception? error = null;
        var operacion = _interfaz.InvokeAsync(() =>
        {
            try
            {
                prueba();
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        operacion.Wait(Limite).ShouldBe(DispatcherOperationStatus.Completed, "La interfaz no terminó.");
        if (error is not null)
        {
            ExceptionDispatchInfo.Throw(error);
        }
    }

    public static void Mostrar(Window ventana)
    {
        SacarDeLaPantalla(ventana);
        ventana.Show();
        Esperar();
    }

    // Toda ventana de prueba pasa por aquí antes de abrirse, también las modales.
    public static void SacarDeLaPantalla(Window ventana)
    {
        FocoSinOtrosProgramas.Conservar(ventana);
        ventana.WindowStartupLocation = WindowStartupLocation.Manual;
        ventana.Left = -5000;
        ventana.Top = -5000;
        ventana.ShowInTaskbar = false;
        ventana.ShowActivated = false;
    }

    // El intento se ve en el aviso previo de WPF: a una ventana deshabilitada, Windows no le da el foco.
    public static void ConOtraVentanaEncima(FrameworkElement conElFoco, Action mientras)
    {
        conElFoco.Focus().ShouldBeTrue();

        // Sin el estilo de WPF-UI, que cambia la transparencia cuando la ventana ya está abierta.
        var otra = new Window { Style = null };
        SacarDeLaPantalla(otra);
        bool intentaronQuitarlo = false;
        bool seguiaIntacto = false;
        otra.Dispatcher.InvokeAsync(
            () =>
            {
                try
                {
                    otra.Focus().ShouldBeTrue();
                    otra.PreviewLostKeyboardFocus += (_, _) => intentaronQuitarlo = true;
                    mientras();
                    Esperar();
                    seguiaIntacto = !intentaronQuitarlo;
                }
                finally
                {
                    otra.Close();
                }
            },
            DispatcherPriority.ApplicationIdle);
        otra.ShowDialog();
        seguiaIntacto.ShouldBeTrue("La página intentó quitarle el foco a la ventana de encima.");
        FocusManager.GetFocusedElement(Window.GetWindow(conElFoco)).ShouldBeSameAs(conElFoco);
    }

    public static void Esperar() =>
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    public void Dispose()
    {
        Ejecutar(() => System.Windows.Application.Current.Shutdown());
        _interfaz.InvokeShutdown();
        _hilo.Join(Limite);
    }

    private static void CrearAplicacion()
    {
        var app = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var diccionarios = app.Resources.MergedDictionaries;
        diccionarios.Add(new ThemesDictionary { Theme = ApplicationTheme.Light });
        diccionarios.Add(new ControlsDictionary());
        foreach (var ruta in new[]
                 {
                     "Tema/Superficies.xaml", "Tema/Estilos.xaml", "Tema/Controles.xaml", "Tema/Listas.xaml",
                     "Ventas/RecursosDeVentas.xaml",
                 })
        {
            diccionarios.Add(new ResourceDictionary
            {
                Source = new Uri($"pack://application:,,,/Treoven;component/{ruta}"),
            });
        }

        app.Resources["BoolAVisibilidad"] = new BooleanToVisibilityConverter();
        app.Resources["BoolAVisibilidadInverso"] = new BoolAVisibilidadInversoConverter();
        app.Resources["Negacion"] = new NegacionConverter();
        app.Resources["CeroAVisible"] = new CeroAVisibleConverter();
        app.Resources["Moneda"] = new MonedaConverter();
        app.Resources["MonedaPromedio"] = new MonedaPromedioConverter();
        app.Resources["ImagenDesdeArchivo"] = new ImagenDesdeArchivoConverter();
        app.Resources["MarcaDelNegocio"] = new MarcaDelNegocio(
            new ConfiguracionFalsa(), new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance);
        new AplicadorDeTema().Aplicar(Paleta.Petroleo);
    }
}
