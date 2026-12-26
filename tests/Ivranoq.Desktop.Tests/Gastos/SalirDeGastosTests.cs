using System.Windows.Controls;
using Ivranoq.Desktop.Gastos;
using Ivranoq.Desktop.Tests.Dobles;
using static Ivranoq.Desktop.Tests.Dobles.TamanoDePagina;

namespace Ivranoq.Desktop.Tests.Gastos;

[Collection(nameof(AplicacionDePrueba))]
public sealed class SalirDeGastosTests(AplicacionDePrueba aplicacion)
{
    // Quien salió ya está escribiendo en otra pantalla: seleccionar ahí haría que la tecla siguiente borrara lo escrito.
    [Fact]
    public void SiYaSeSalioDeLaPagina_NoTocaElCampoDeLaOtra() => PantallaDeGastos.Abrir(
        aplicacion,
        (marco, gastos) =>
        {
            var pagina = (GastosPage)marco.Content;
            var otro = new TextBox { Text = "a medio escribir" };
            marco.Navigate(new Page { Content = otro });
            AplicacionDePrueba.Esperar();
            pagina.IsLoaded.ShouldBeFalse();
            otro.Focus().ShouldBeTrue();

            // La primera lectura es la del mes; la segunda, la del anterior.
            gastos.Servicio.Responder(0);
            AplicacionDePrueba.Esperar();
            gastos.Servicio.Responder(1);
            AplicacionDePrueba.Esperar();

            gastos.ViewModel.Fijos.ShouldNotBeEmpty();
            gastos.ViewModel.VieneARegistrar.ShouldBeTrue();
            otro.IsKeyboardFocused.ShouldBeTrue();
            otro.SelectedText.ShouldBeEmpty();
        },
        AnchoChico,
        AltoChico,
        gastos =>
        {
            gastos.PorRegistrar.Pedir();
            gastos.Servicio.Retener = true;
        });
}
