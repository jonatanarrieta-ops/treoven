using Treoven.Desktop.Seguridad;
using Treoven.Desktop.Tests.Dobles;

namespace Treoven.Desktop.Tests.Seguridad;

[Collection(nameof(AplicacionDePrueba))]
public class VentanaAccesoTests(AplicacionDePrueba aplicacion)
{
    private const string Clave = "Nueva-1234";
    private const string Pregunta = "¿Seguro que quiere cerrar el programa?";

    [Fact]
    public void Cerrar_ConElCodigoNuevoSinAnotar_LoAdvierte() => aplicacion.Ejecutar(() =>
    {
        var dialogos = new DialogosFalsos { Confirmar = false };
        var vm = new VentanaAccesoViewModel(new AccesoFalso());
        var ventana = new VentanaAcceso(vm, dialogos);
        AplicacionDePrueba.Mostrar(ventana);
        try
        {
            Cerrar(ventana);
            dialogos.UltimoMensaje.ShouldBe(Pregunta);

            vm.OlvideContrasenaCommand.Execute(null);
            vm.CodigoEscrito = AccesoFalso.CodigoAnterior;
            vm.Contrasena = Clave;
            vm.Confirmacion = Clave;
            vm.RecuperarCommand.Execute(null);
            Cerrar(ventana);
            dialogos.UltimoMensaje.ShouldBe($"{CodigoDeRecuperacion.AdvertenciaSinAnotar}\n\n{Pregunta}");
            ventana.IsVisible.ShouldBeTrue();

            vm.CodigoAnotado = true;
            Cerrar(ventana);
            dialogos.UltimoMensaje.ShouldBe(Pregunta);
        }
        finally
        {
            dialogos.Confirmar = true;
            Cerrar(ventana);
        }
    });

    private static void Cerrar(VentanaAcceso ventana)
    {
        ventana.Close();
        AplicacionDePrueba.Esperar();
    }
}
