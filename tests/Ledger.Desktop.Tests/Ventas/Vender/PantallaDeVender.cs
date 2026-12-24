using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Vender;
using static Ledger.Desktop.Tests.Dobles.ArbolVisual;

namespace Ledger.Desktop.Tests.Ventas.Vender;

// Abre la pantalla de vender y busca en ella.
internal static class PantallaDeVender
{
    public static void Abrir(
        AplicacionDePrueba aplicacion,
        VentasFalsas ventas,
        ProductosFalsos productos,
        Action<Frame, VenderViewModel> prueba,
        VentanasDeCajaFalsas? caja = null,
        RecibosFalsos? recibos = null) => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var vm = new VenderViewModel(
            ventas, productos, new ImagenesFalsas(), caja ?? new VentanasDeCajaFalsas(),
            (recibos ?? new RecibosFalsos()).ViewModel(), new RegistroFalso<VenderViewModel>());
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

    public static void Ir(Frame marco, Page pagina)
    {
        marco.Navigate(pagina);
        AplicacionDePrueba.Esperar();
    }
}
