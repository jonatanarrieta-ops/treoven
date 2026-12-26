using System.Windows.Controls;
using System.Windows.Input;
using Treoven.Desktop.Productos;
using Treoven.Desktop.Tests.Compras;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Tests.Ventas.Vender;
using static Treoven.Desktop.Tests.Dobles.ArbolVisual;

namespace Treoven.Desktop.Tests.Productos;

[Collection(nameof(AplicacionDePrueba))]
public sealed class VentanaProductoTests(AplicacionDePrueba aplicacion)
{
    [Theory]
    [InlineData(FormaDeCerrar.Cancelar)]
    [InlineData(FormaDeCerrar.Esc)]
    [InlineData(FormaDeCerrar.Equis)]
    public void Cerrar_SinCambios_NoPregunta(FormaDeCerrar forma) => Abrir((ventana, _, dialogos) =>
    {
        Cerrar(ventana, forma);

        dialogos.Preguntas.ShouldBe(0);
        ventana.IsVisible.ShouldBeFalse();
    });

    [Theory]
    [InlineData(FormaDeCerrar.Cancelar)]
    [InlineData(FormaDeCerrar.Esc)]
    [InlineData(FormaDeCerrar.Equis)]
    public void Cerrar_ConAlgoEscrito_PreguntaAntesDePerderlo(FormaDeCerrar forma) => Abrir((ventana, vm, dialogos) =>
    {
        vm.Nombre = "Libreta";

        Cerrar(ventana, forma);

        dialogos.Preguntas.ShouldBe(1);
        ventana.IsVisible.ShouldBeTrue();
        vm.Nombre.ShouldBe("Libreta");

        dialogos.Confirmar = true;
        Cerrar(ventana, forma);

        dialogos.Preguntas.ShouldBe(2);
        ventana.IsVisible.ShouldBeFalse();
    });

    private void Abrir(Action<VentanaProducto, ProductoViewModel, DialogosFalsos> prueba) => aplicacion.Ejecutar(() =>
    {
        var dialogos = new DialogosFalsos { Confirmar = false };
        var vm = new ProductoViewModel(new ProductosFalsos(), new ImagenesFalsas(), dialogos);
        vm.CargarAsync(null).IsCompletedSuccessfully.ShouldBeTrue();
        var ventana = new VentanaProducto(vm, dialogos);
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            prueba(ventana, vm, dialogos);
        }
        finally
        {
            dialogos.Confirmar = true;
            ventana.Close();
            AplicacionDePrueba.Esperar();
        }
    });

    private static void Cerrar(VentanaProducto ventana, FormaDeCerrar forma)
    {
        if (forma == FormaDeCerrar.Equis)
        {
            ventana.Close();
        }
        else
        {
            var cancelar = Descendientes<Button>(ventana).Single(b => b.Content is "Cancelar");
            cancelar.Focus().ShouldBeTrue();
            Teclado.Presionar(forma == FormaDeCerrar.Esc ? Key.Escape : Key.Enter);
        }

        AplicacionDePrueba.Esperar();
    }
}
