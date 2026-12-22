using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Navigation;
using Ledger.Desktop.Common;
using Ledger.Desktop.Gastos;
using Ledger.Desktop.Tests.Dobles;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;

namespace Ledger.Desktop.Tests.Gastos;

// La página de Gastos dibujada de verdad, con el servicio falso.
internal static class PantallaDeGastos
{
    public static void Abrir(
        AplicacionDePrueba aplicacion, Action<Frame, GastosDePrueba> prueba, double ancho, double alto, Action<GastosDePrueba>? preparar) =>
        aplicacion.Ejecutar(() =>
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
            var gastos = new GastosDePrueba();
            preparar?.Invoke(gastos);
            var marco = new Frame
            {
                Name = "Marco", NavigationUIVisibility = NavigationUIVisibility.Hidden, Width = ancho, Height = alto,
            };
            var ventana = new Window { Content = marco, Width = ancho + 40, Height = alto + 60 };
            AplicacionDePrueba.Mostrar(ventana);
            try
            {
                marco.Navigate(new GastosPage(gastos.ViewModel) { Language = XmlLanguage.GetLanguage("es-CO") });
                AplicacionDePrueba.Esperar();
                prueba(marco, gastos);
            }
            finally
            {
                ventana.Close();
            }
        });

    public static void Elegir(GastosDePrueba gastos, Periodo periodo)
    {
        gastos.ViewModel.Fechas.Seleccionado = gastos.ViewModel.Fechas.Opciones.Single(o => o.Periodo == periodo);
        AplicacionDePrueba.Esperar();
    }

    public static void Presionar(Key tecla)
    {
        Teclado.Presionar(tecla);
        AplicacionDePrueba.Esperar();
    }

    public static void Escribir(string texto)
    {
        var campo = Keyboard.FocusedElement.ShouldBeAssignableTo<TextBox>()!;
        campo.SelectedText = texto;
        AplicacionDePrueba.Esperar();
    }

    public static object FilaEnfocada() => Keyboard.FocusedElement.ShouldBeAssignableTo<Button>()!.DataContext;

    public static Button Renglon(DependencyObject raiz, Guid gasto) =>
        Descendientes<Button>(raiz).Single(b => b.DataContext is FilaDeGasto fila && fila.Gasto.Id == gasto);

    public static Point Lugar(UIElement raiz, UIElement elemento) => elemento.TranslatePoint(default, raiz);

    public static Point Lugar(UIElement raiz, string lista) => Lugar(raiz, Con<ListaDeFichas>(raiz, lista));

    public static T Con<T>(DependencyObject raiz, string? nombre = null)
        where T : FrameworkElement => Descendientes<T>(raiz).Single(e => nombre is null || e.Name == nombre);
}
