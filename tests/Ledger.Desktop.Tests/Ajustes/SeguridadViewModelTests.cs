using Ledger.Desktop.Ajustes;
using Ledger.Desktop.Seguridad;
using Ledger.Desktop.Tests.Dobles;

namespace Ledger.Desktop.Tests.Ajustes;

public sealed class SeguridadViewModelTests
{
    private readonly SeguridadViewModel _vm = new(new AccesoFalso());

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

    private void Escribir(string actual)
    {
        _vm.ContrasenaActual = actual;
        _vm.ContrasenaNueva = "Nueva-1234";
        _vm.Confirmacion = "Nueva-1234";
    }
}
