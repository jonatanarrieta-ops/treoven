using System.IO;
using Treoven.Desktop.Ajustes;
using Treoven.Desktop.Seguridad;
using Treoven.Desktop.Tests.Dobles;

namespace Treoven.Desktop.Tests.Ajustes;

public sealed class SeguridadViewModelTests
{
    private readonly AccesoFalso _acceso = new();
    private readonly SeguridadViewModel _vm;

    public SeguridadViewModelTests() => _vm = new SeguridadViewModel(_acceso);

    [Fact]
    public async Task CambiarContrasena_LimpiaLosCampos()
    {
        Escribir(AccesoFalso.Correcta);

        await _vm.CambiarContrasenaCommand.ExecuteAsync(null);

        _vm.ContrasenaActual.ShouldBeEmpty();
        _vm.ContrasenaNueva.ShouldBeEmpty();
        _vm.Confirmacion.ShouldBeEmpty();
        _vm.Aviso.Mensaje.ShouldBe("Contraseña cambiada. Úsela la próxima vez que abra el programa.");
    }

    [Fact]
    public async Task CambiarContrasena_SiFalla_AvisaYConservaLoEscrito()
    {
        Escribir("otra");

        await _vm.CambiarContrasenaCommand.ExecuteAsync(null);

        _vm.Aviso.Mensaje.ShouldBe("La contraseña no es correcta.");
        _vm.ContrasenaNueva.ShouldBe("Nueva-1234");
    }

    [Fact]
    public async Task GenerarCodigo_LoMuestraUnaSolaVez()
    {
        Escribir(AccesoFalso.Correcta);

        await _vm.GenerarCodigoCommand.ExecuteAsync(null);

        _vm.CodigoNuevo.ShouldBe(AccesoFalso.CodigoGenerado);
        _vm.HayCodigoNuevo.ShouldBeTrue();
        _vm.ContrasenaActual.ShouldBeEmpty();

        _vm.CodigoAnotado = true;
        _vm.OcultarCodigoCommand.Execute(null);

        _vm.CodigoNuevo.ShouldBeEmpty();
        _vm.HayCodigoNuevo.ShouldBeFalse();
    }

    [Fact]
    public async Task OcultarCodigo_PideHaberloAnotado()
    {
        Escribir(AccesoFalso.Correcta);
        await _vm.GenerarCodigoCommand.ExecuteAsync(null);
        _vm.OcultarCodigoCommand.CanExecute(null).ShouldBeFalse();

        _vm.CodigoAnotado = true;
        _vm.OcultarCodigoCommand.CanExecute(null).ShouldBeTrue();

        Escribir(AccesoFalso.Correcta);
        await _vm.GenerarCodigoCommand.ExecuteAsync(null);
        _vm.OcultarCodigoCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task CodigoSinAnotar_AvisaAlSalirYAnotadoNo()
    {
        _vm.AdvertenciaAlSalir.ShouldBeNull();
        Escribir(AccesoFalso.Correcta);
        await _vm.GenerarCodigoCommand.ExecuteAsync(null);

        _vm.AdvertenciaAlSalir.ShouldBe(CodigoDeRecuperacion.AdvertenciaSinAnotar);

        _vm.CodigoAnotado = true;
        _vm.AdvertenciaAlSalir.ShouldBeNull();
    }

    // Las dos guardan el acceso entero: juntas, la última devolvería la contraseña de antes.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task MientrasUnaAccionTrabaja_NingunaSePuedeEmpezar(bool cambiando)
    {
        var espera = new TaskCompletionSource();
        _acceso.Espera = espera.Task;
        Escribir(AccesoFalso.Correcta);

        var trabajo = (cambiando ? _vm.CambiarContrasenaCommand : _vm.GenerarCodigoCommand).ExecuteAsync(null);

        _vm.CambiarContrasenaCommand.CanExecute(null).ShouldBeFalse();
        _vm.GenerarCodigoCommand.CanExecute(null).ShouldBeFalse();

        espera.SetResult();
        await trabajo;
        _vm.CambiarContrasenaCommand.CanExecute(null).ShouldBeTrue();
        _vm.GenerarCodigoCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task SiLaAccionFalla_SePuedeIntentarOtraVez()
    {
        _acceso.Espera = Task.FromException(new IOException());
        Escribir(AccesoFalso.Correcta);

        await Should.ThrowAsync<IOException>(() => _vm.GenerarCodigoCommand.ExecuteAsync(null));

        _vm.GenerarCodigoCommand.CanExecute(null).ShouldBeTrue();
        _vm.AdvertenciaAlSalir.ShouldBeNull();
    }

    [Fact]
    public async Task MientrasSeGeneraElCodigo_AvisaAlSalir()
    {
        var espera = new TaskCompletionSource();
        _acceso.Espera = espera.Task;
        Escribir(AccesoFalso.Correcta);

        var trabajo = _vm.GenerarCodigoCommand.ExecuteAsync(null);

        _vm.AdvertenciaAlSalir.ShouldNotBeNull().ShouldContain("generando el código nuevo");

        espera.SetResult();
        await trabajo;
        _vm.AdvertenciaAlSalir.ShouldBe(CodigoDeRecuperacion.AdvertenciaSinAnotar);
    }

    private void Escribir(string actual)
    {
        _vm.ContrasenaActual = actual;
        _vm.ContrasenaNueva = "Nueva-1234";
        _vm.Confirmacion = "Nueva-1234";
    }
}
