using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Desktop.Tests.Ventas.Lista;
using Ivranoq.Desktop.Tests.Ventas.Vender;
using Ivranoq.Desktop.Ventas.Lista;
using Ivranoq.Desktop.Ventas.Vender;
using static Ivranoq.Desktop.Tests.Dobles.ArbolVisual;

namespace Ivranoq.Desktop.Tests.Ventas;

[Collection(nameof(AplicacionDePrueba))]
public sealed class CasillaDeComisionTests(AplicacionDePrueba aplicacion)
{
    [Fact]
    public void AlCobrar_SuMarcoDeFocoSeVeCompleto() => PantallaDeVender.Abrir(
        aplicacion, new Vender.VentasFalsas(), new ProductosFalsos(), (marco, vm) =>
        {
            var cobro = Descendientes<PanelDeCobro>(marco).Single();
            vm.AgregarCommand.Execute(vm.Productos[1]);
            Descendientes<ToggleButton>(cobro).Single(b => b.Name == "MasOpciones").IsChecked = true;
            AplicacionDePrueba.Esperar();

            RevisarLaCasillaDe(cobro, marco);
        });

    [Fact]
    public void AlCorregirUnaVenta_SuMarcoDeFocoSeVeCompleto() => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var detalle = new DetalleVentaViewModel(
            new ConsultaFalsa(), new Lista.VentasFalsas(), new CobrosFalsos(), new Lista.ImagenesFalsas(), new DialogosFalsos(),
            new RecibosFalsos().ViewModel(), new RelojFijo(new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-5))));
        var panel = new PanelDetalleDeVenta { DataContext = detalle, Width = 382 };
        var ventana = new Window { Content = panel, Width = 500, Height = 600 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            detalle.CargarAsync(DatosDeVentas.VentaDos).IsCompleted.ShouldBeTrue();
            detalle.AbrirCommand.Execute(FormularioDeVenta.Correccion);
            AplicacionDePrueba.Esperar();

            RevisarLaCasillaDe(Descendientes<FormularioDeCorreccion>(panel).Single(), panel);
        }
        finally
        {
            ventana.Close();
        }
    });

    private static void RevisarLaCasillaDe(DependencyObject formulario, FrameworkElement pantalla)
    {
        var casilla = Descendientes<CheckBox>(formulario).Single();
        casilla.BringIntoView();
        AplicacionDePrueba.Esperar();
        casilla.ActualWidth.ShouldBeGreaterThan(0);

        MarcoDeFoco.EstaCompleto(casilla, pantalla);
    }
}
