using System.Globalization;
using System.Windows;
using Ledger.Desktop.Respaldos;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Tests.Ventas.Lista;

namespace Ledger.Desktop.Tests.Respaldos;

[Collection(nameof(AplicacionDePrueba))]
public sealed class SeccionRespaldosTests(AplicacionDePrueba aplicacion)
{
    // Volver a leer trae los mismos respaldos: con el envoltorio de WPF, el lector se quedaría con los que ya no están.
    [Fact]
    public void DespuesDeVolverALeer_LosLectoresVenElBotonDeCadaRespaldo() => aplicacion.Ejecutar(() =>
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var vm = new RespaldosViewModel(
            new RespaldosFalsos(), new DialogosFalsos(), new SistemaFalso(),
            new RelojFijo(new DateTimeOffset(2026, 12, 2, 18, 0, 0, TimeSpan.FromHours(-5))));
        var ventana = new Window { Content = new SeccionRespaldos { DataContext = vm }, Width = 1000, Height = 1000 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            vm.CargarAsync().IsCompletedSuccessfully.ShouldBeTrue();
            AplicacionDePrueba.Esperar();
            LectorDePantalla.Leer(ventana, "ListaDeRespaldos").ShouldNotBeEmpty();

            vm.CargarAsync().IsCompletedSuccessfully.ShouldBeTrue();
            AplicacionDePrueba.Esperar();

            var leido = LectorDePantalla.Leer(ventana, "ListaDeRespaldos");
            leido.Count(e => e.EsBoton && e.SeVe).ShouldBe(2);
            leido.ShouldAllBe(e => !e.Nombre.Contains('{'));
        }
        finally
        {
            ventana.Close();
        }
    });
}
