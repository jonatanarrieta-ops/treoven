using System.Windows.Threading;
using Treoven.Application.Configuracion;
using Treoven.Desktop.Ajustes;
using Treoven.Desktop.Asistente;
using Treoven.Desktop.Common;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Domain.Common;
using Microsoft.Extensions.Logging.Abstractions;

namespace Treoven.Desktop.Tests.Asistente;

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

    // Terminado llega cuando todavía se está guardando: ese cierre no se debe cancelar.
    [Fact]
    public void Terminar_MientrasSeGuarda_CierraLaVentana() => aplicacion.Ejecutar(() =>
    {
        var vm = NuevoViewModel(new AccesoFalso());
        var ventana = new VentanaAsistente(vm, _dialogos);
        AplicacionDePrueba.SacarDeLaPantalla(ventana);
        bool guardando = false;
        bool cerrada = false;
        vm.Terminado += (_, _) => guardando = vm.Guardando;

        // ShowDialog no vuelve hasta que la ventana se cierra: los pasos se dan con ella ya abierta.
        ventana.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
        {
            try
            {
                vm.ContinuarCommand.Execute(null);
                vm.TiendaElegida = vm.Tiendas[0];
                vm.ContinuarCommand.Execute(null);
                vm.ContinuarCommand.Execute(null);
                cerrada = !ventana.IsVisible;
            }
            finally
            {
                // Si no se cerró sola, la prueba no se debe quedar esperando.
                _dialogos.Confirmar = true;
                ventana.Close();
            }
        });
        var completar = ventana.CompletarAsync(EstadoDelAsistente.PorPersonalizar);

        guardando.ShouldBeTrue();
        cerrada.ShouldBeTrue();
        completar.Result.ShouldBeTrue();
        _dialogos.Preguntas.ShouldBe(0);
    });

    private AsistenteViewModel NuevoViewModel(AccesoFalso acceso)
    {
        var marca = new MarcaDelNegocio(new ConfiguracionFalsa(), new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance);
        return new AsistenteViewModel(
            acceso,
            new AsistenteFalso(),
            marca,
            new LogoViewModel(marca, _dialogos),
            new ColoresViewModel(marca),
            new DatosDelReciboViewModel());
    }

    private void ConLaContrasenaEnviada(Action<VentanaAsistente, AsistenteViewModel> prueba) => aplicacion.Ejecutar(() =>
    {
        var vm = NuevoViewModel(new AccesoFalso { AlConfigurar = (_, _, _) => _respuesta.Task });
        vm.NombreNegocio = "Moda Urbana";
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
