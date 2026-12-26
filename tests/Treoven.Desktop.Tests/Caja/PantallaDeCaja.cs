using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Navigation;
using Treoven.Application.Caja;
using Treoven.Desktop.Caja;
using Treoven.Desktop.Tests.Dobles;
using static Treoven.Desktop.Tests.Dobles.ArbolVisual;
using static Treoven.Desktop.Tests.Dobles.TamanoDePagina;

namespace Treoven.Desktop.Tests.Caja;

internal static class PantallaDeCaja
{
    public static void Abrir(
        AplicacionDePrueba aplicacion, EstadoDeCaja estado, Action<Frame, CajaDePrueba> prueba, double ancho = AnchoGrande, double alto = AltoGrande) =>
        aplicacion.Ejecutar(() =>
        {
            var caja = new CajaDePrueba(estado);
            var marco = new Frame
            {
                Name = "Marco",
                NavigationUIVisibility = NavigationUIVisibility.Hidden,
                Width = ancho,
                Height = alto,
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
