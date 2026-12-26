using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Navigation;
using Ivranoq.Desktop.Balance;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Desktop.Tests.Ventas.Lista;
using static Ivranoq.Desktop.Tests.Dobles.ArbolVisual;

namespace Ivranoq.Desktop.Tests.Balance;

internal sealed class PantallaDeBalance
{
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
                NavigationUIVisibility = NavigationUIVisibility.Hidden,
                Width = tamano.Width,
                Height = tamano.Height,
            };
            var ventana = new Window { Content = marco, Width = tamano.Width + 40, Height = tamano.Height + 60 };
            AplicacionDePrueba.Mostrar(ventana);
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

    public T Con<T>(string nombre)
        where T : FrameworkElement =>
        Descendientes<T>(Ventana).Where(e => e.Name == nombre).ShouldHaveSingleItem($"No está {nombre}.");

    public IEnumerable<string> Textos(string pieza) =>
        Descendientes<TextBlock>(Con<FrameworkElement>(pieza)).Where(t => t.IsVisible && t.Text.Length > 0).Select(t => t.Text);
}
