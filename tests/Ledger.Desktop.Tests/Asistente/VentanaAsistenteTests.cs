using Ledger.Desktop.Ajustes;
using Ledger.Desktop.Asistente;
using Ledger.Desktop.Common;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ledger.Desktop.Tests.Asistente;

[Collection(nameof(AplicacionDePrueba))]
public class VentanaAsistenteTests(AplicacionDePrueba aplicacion)
{
    private const string Clave = "Nueva-1234";
    private const string Pregunta = "¿Seguro que quiere cerrar el programa?";

    private readonly DialogosFalsos _dialogos = new() { Confirmar = false };
    private readonly TaskCompletionSource<Resultado<string>> _respuesta = new();

    [Fact]
    public void Cerrar_MientrasSeGuarda_NoPreguntaNiCierra() => ConLaContrasenaEnviada((ventana, vm) =>
    {
        Cerrar(ventana);

        _dialogos.Preguntas.ShouldBe(0);
        ventana.IsVisible.ShouldBeTrue();

        Responder();
        Cerrar(ventana);

        _dialogos.Preguntas.ShouldBe(1);
    });

    [Fact]
    public void Cerrar_ConElCodigoSinAnotar_LoAdvierte() => ConLaContrasenaEnviada((ventana, vm) =>
    {
        Responder();

        Cerrar(ventana);

        _dialogos.UltimoMensaje.ShouldBe($"{vm.AdvertenciaAlCerrar}\n\n{Pregunta}");

        vm.CodigoAnotado = true;
        Cerrar(ventana);

        _dialogos.UltimoMensaje.ShouldBe(Pregunta);
    });

    private void ConLaContrasenaEnviada(Action<VentanaAsistente, AsistenteViewModel> prueba) => aplicacion.Ejecutar(() =>
    {
        var marca = new MarcaDelNegocio(new ConfiguracionFalsa(), new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance);
        var vm = new AsistenteViewModel(
            new AccesoFalso { AlConfigurar = (_, _, _) => _respuesta.Task },
            new AsistenteFalso(),
            marca,
            new LogoViewModel(marca, _dialogos),
            new ColoresViewModel(marca),
            new DatosDelReciboViewModel())
        {
            NombreNegocio = "Moda Urbana",
        };
        var ventana = new VentanaAsistente(vm, _dialogos);
        AplicacionDePrueba.Mostrar(ventana);
        vm.ContinuarCommand.Execute(null);
        vm.Contrasena = Clave;
        vm.Confirmacion = Clave;
        vm.ContinuarCommand.Execute(null);

        prueba(ventana, vm);

        _dialogos.Confirmar = true;
        Cerrar(ventana);
        ventana.IsVisible.ShouldBeFalse();
    });

    private void Responder()
    {
        _respuesta.SetResult(Resultado.Exito(AccesoFalso.CodigoGenerado));
        AplicacionDePrueba.Esperar();
    }

    private static void Cerrar(VentanaAsistente ventana)
    {
        ventana.Close();
        AplicacionDePrueba.Esperar();
    }
}
