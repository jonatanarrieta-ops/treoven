using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Ledger.Desktop.Balance;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Lista;

namespace Ledger.Desktop.Tests.Balance;

[Collection(nameof(AplicacionDePrueba))]
public sealed class BalancePageTests(AplicacionDePrueba aplicacion)
{
    private static readonly string[] Comparados =
        ["Periodo anterior: $ 200.000", "Este periodo: $ 220.000"];

    private static readonly string[] Etiquetas = ["Efectivo", "WhatsApp", "Libretas"];

    // Volver a leer trae los mismos guardados: con el envoltorio de WPF, el lector se quedaría con los que ya no están.
    [Fact]
    public void DespuesDeVolverALeer_LosLectoresVenLosDiasYLosGuardados() => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var servicio = new BalanceFalso();
        servicio.GuardarAsync(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        var vm = new BalanceViewModel(
            servicio, new DialogosFalsos(), new RelojFijo(new DateTimeOffset(2026, 12, 15, 9, 0, 0, TimeSpan.FromHours(-5))));
        var marco = new Frame();
        var ventana = new Window { Content = marco, Width = 1050, Height = 1500 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            marco.Navigate(new BalancePage(vm));
            AplicacionDePrueba.Esperar();
            LectorDePantalla.Leer(ventana, "Contenido").ShouldNotBeEmpty();

            vm.CargarAsync().IsCompletedSuccessfully.ShouldBeTrue();
            AplicacionDePrueba.Esperar();

            var leido = LectorDePantalla.Leer(ventana, "Contenido").Where(e => e.SeVe).ToList();
            leido.ShouldContain(e => e.Nombre == "Jueves 3 de diciembre: $ 1.000.000");
            leido.Count(e => e.Nombre.Contains("de diciembre: $", StringComparison.Ordinal)).ShouldBe(31);
            leido.Select(e => e.Nombre).Where(Comparados.Contains).ShouldBe(Comparados);
            foreach (string etiqueta in Etiquetas)
            {
                leido.ShouldContain(e => e.Nombre == etiqueta);
            }

            leido.ShouldContain(e => e.EsBoton && e.Nombre == "Eliminar esta copia");
            leido.ShouldAllBe(e => !e.Nombre.Contains('{'));
        }
        finally
        {
            ventana.Close();
        }
    });
}
