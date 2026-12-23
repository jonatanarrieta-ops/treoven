using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Navigation;
using Ledger.Application.Caja;
using Ledger.Desktop.Caja;
using Ledger.Desktop.Tests.Dobles;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;

namespace Ledger.Desktop.Tests.Caja;

// La página de Caja dibujada de verdad, con el servicio falso.
internal static class PantallaDeCaja
{
    public static void Abrir(
        AplicacionDePrueba aplicacion, EstadoDeCaja estado, Action<Frame, CajaDePrueba> prueba, double ancho = 1018, double alto = 662) =>
        aplicacion.Ejecutar(() =>
        {
            var caja = new CajaDePrueba(estado);
            var marco = new Frame
            {
                Name = "Marco", NavigationUIVisibility = NavigationUIVisibility.Hidden, Width = ancho, Height = alto,
            };
            var ventana = new Window { Content = marco, Width = ancho + 40, Height = alto + 60 };
            AplicacionDePrueba.Mostrar(ventana);
            try
            {
                marco.Navigate(new CajaPage(caja.ViewModel) { Language = XmlLanguage.GetLanguage("es-CO") });
                AplicacionDePrueba.Esperar();
                prueba(marco, caja);
            }
            finally
            {
                ventana.Close();
            }
        });

    public static void Presionar(Key tecla)
    {
        Teclado.Soltar(tecla);
        Teclado.Presionar(tecla);
        AplicacionDePrueba.Esperar();
    }

    // Lanza el aviso de WPF: la prueba no depende de qué ventana está al frente.
    public static void Reactivar(Window ventana)
    {
        typeof(Window).GetMethod("OnActivated", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(ventana, [EventArgs.Empty]);
        AplicacionDePrueba.Esperar();
    }

    public static Button Boton(DependencyObject raiz, string texto) =>
        Descendientes<Button>(raiz).Single(b => b.IsVisible && b.Content as string == texto);

    public static T Con<T>(DependencyObject raiz, string nombre)
        where T : FrameworkElement => Descendientes<T>(raiz).Single(e => e.Name == nombre);

    public static ListBox Lista(DependencyObject raiz) => Con<ListBox>(raiz, "Lista");
}
