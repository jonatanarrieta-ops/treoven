using Ledger.Desktop.Ajustes;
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
        _vm.Aviso.Mensaje.ShouldBe("Contraseña cambiada. Úsela la próxima vez que abra el sistema.");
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

        // Al volver a la sección ya no está.
        await _vm.CargarAsync();

        _vm.CodigoNuevo.ShouldBeEmpty();
        _vm.HayCodigoNuevo.ShouldBeFalse();
    }

    private void Escribir(string actual)
    {
        _vm.ContrasenaActual = actual;
        _vm.ContrasenaNueva = "Nueva-1234";
        _vm.Confirmacion = "Nueva-1234";
    }
}
