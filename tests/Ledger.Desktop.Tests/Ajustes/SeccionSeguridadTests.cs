using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Ledger.Desktop.Ajustes;
using Ledger.Desktop.Seguridad;
using Ledger.Desktop.Tests.Dobles;

namespace Ledger.Desktop.Tests.Ajustes;

[Collection(nameof(AplicacionDePrueba))]
public sealed class SeccionSeguridadTests(AplicacionDePrueba aplicacion)
{
    [Fact]
    public void CodigoNuevo_SeMuestraEnLaMismaPiezaDelAsistente_YSeOcultaAlAnotarlo() => aplicacion.Ejecutar(() =>
    {
        var vm = new SeguridadViewModel(new AccesoFalso()) { ContrasenaActual = AccesoFalso.Correcta };
        var seccion = new SeccionSeguridad { DataContext = vm };
        var ventana = new Window { Content = seccion, Width = 900, Height = 800 };
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            var codigo = Descendientes<CodigoDeRecuperacion>(seccion).Single();
            codigo.IsVisible.ShouldBeFalse();

            vm.GenerarCodigoCommand.Execute(null);
            AplicacionDePrueba.Esperar();

            codigo.IsVisible.ShouldBeTrue();
            codigo.Codigo.ShouldBe(AccesoFalso.CodigoGenerado);
            var ocultar = Descendientes<Button>(seccion).Single(b => Equals(b.Content, "Ocultar el código"));
            ocultar.IsEnabled.ShouldBeFalse();

            codigo.Anotado = true;
            AplicacionDePrueba.Esperar();
            ocultar.IsEnabled.ShouldBeTrue();
            vm.OcultarCodigoCommand.Execute(null);
            AplicacionDePrueba.Esperar();

            codigo.IsVisible.ShouldBeFalse();
        }
        finally
        {
            ventana.Close();
        }
    });

    private static IEnumerable<T> Descendientes<T>(DependencyObject raiz) =>
        Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(raiz))
            .Select(i => VisualTreeHelper.GetChild(raiz, i))
            .SelectMany(h => h is T encontrado ? Descendientes<T>(h).Prepend(encontrado) : Descendientes<T>(h));
}
