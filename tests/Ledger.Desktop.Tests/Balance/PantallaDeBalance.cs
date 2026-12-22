using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Navigation;
using System.Windows.Threading;
using Ledger.Desktop.Balance;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Lista;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;

namespace Ledger.Desktop.Tests.Balance;

// La página de Balance dibujada de verdad, con el servicio falso y el 15 de diciembre de 2026 como hoy.
internal sealed class PantallaDeBalance
{
    // Lo que le queda a la página en una ventana de 900 × 600 y en una de 1100 × 700.
    public static readonly Size Pequena = new(818, 562);
    public static readonly Size Mediana = new(1018, 662);

    private const int RecibeElFoco = 0x0007;
    private const int PierdeElFoco = 0x0008;

    private PantallaDeBalance(Window ventana, BalanceViewModel viewModel, DialogosFalsos dialogos) =>
        (Ventana, ViewModel, Dialogos) = (ventana, viewModel, dialogos);

    public Window Ventana { get; }

    public BalanceViewModel ViewModel { get; }

    public DialogosFalsos Dialogos { get; }

    public static void Abrir(
        AplicacionDePrueba aplicacion, Size tamano, Action<BalanceFalso> preparar, Action<PantallaDeBalance> prueba) =>
        aplicacion.Ejecutar(() =>
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
            var servicio = new BalanceFalso();
            preparar(servicio);
            var dialogos = new DialogosFalsos();
            var viewModel = new BalanceViewModel(
                servicio,
                new BalancesGuardadosViewModel(servicio, dialogos),
                new RelojFijo(new DateTimeOffset(2026, 12, 15, 9, 0, 0, TimeSpan.FromHours(-5))));
            var marco = new Frame
            {
                NavigationUIVisibility = NavigationUIVisibility.Hidden, Width = tamano.Width, Height = tamano.Height,
            };
            var ventana = new Window { Content = marco, Width = tamano.Width + 40, Height = tamano.Height + 60 };
            AplicacionDePrueba.Mostrar(ventana);
            ((HwndSource)PresentationSource.FromVisual(ventana)).AddHook(SinOtrosProgramas);
            try
            {
                marco.Navigate(new BalancePage(viewModel) { Language = XmlLanguage.GetLanguage("es-CO") });
                AplicacionDePrueba.Esperar();
                prueba(new PantallaDeBalance(ventana, viewModel, dialogos));
            }
            finally
            {
                ventana.Close();
            }
        });

    public static void Presionar(Key tecla)
    {
        Teclado.Presionar(tecla);
        AplicacionDePrueba.Esperar();
    }

    // Lo que tiene ese nombre en el XAML de la página o de una de sus piezas.
    public T Con<T>(string nombre)
        where T : FrameworkElement =>
        Descendientes<T>(Ventana).Where(e => e.Name == nombre).ShouldHaveSingleItem($"No está {nombre}.");

    public IEnumerable<string> Textos(string pieza) =>
        Descendientes<TextBlock>(Con<FrameworkElement>(pieza)).Where(t => t.IsVisible && t.Text.Length > 0).Select(t => t.Text);

    // Cuando otro programa pasa al frente, Windows le quita el foco a la ventana sin decir a cuál se lo da. Aquí lo recupera
    // sin volver al frente, y WPF no se entera de que se fue ni de que volvió: solo lo mueve la página.
    private static nint SinOtrosProgramas(nint ventana, int mensaje, nint otra, nint dato, ref bool atendido)
    {
        if (mensaje == PierdeElFoco && (otra == 0 || otra == ventana))
        {
            atendido = true;
            if (otra == 0)
            {
                Dispatcher.CurrentDispatcher.InvokeAsync(() => SetFocus(ventana), DispatcherPriority.Send);
            }
        }
        else if (mensaje == RecibeElFoco)
        {
            atendido |= Keyboard.FocusedElement is not null;
        }

        return 0;
    }

    [DllImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint SetFocus(nint ventana);
}
