using Ivranoq.Desktop.Asistente;
using Ivranoq.Desktop.Tests.Dobles;
using Ivranoq.Domain.Common;

namespace Ivranoq.Desktop.Tests.Asistente;

public sealed class AsistenteContrasenaTests : PruebasDelAsistente
{
    [Fact]
    public async Task Continuar_ConContrasenaValida_MuestraElCodigoYLimpiaLosCampos()
    {
        await LlegarAsync(PasoDelAsistente.Contrasena);
        _vm.Numero.ShouldBe(2);

        await CrearContrasenaAsync();

        _vm.Paso.ShouldBe(PasoDelAsistente.Codigo);
        _vm.Numero.ShouldBe(2);
        _vm.Codigo.ShouldBe(AccesoFalso.CodigoGenerado);
        _vm.Contrasena.ShouldBeEmpty();
        _vm.Confirmacion.ShouldBeEmpty();
    }

    [Fact]
    public async Task Continuar_ConContrasenaQueNoSirve_AvisaYNoAvanza()
    {
        await LlegarAsync(PasoDelAsistente.Contrasena);
        _acceso.AlConfigurar = (_, _, _) => Task.FromResult(Resultado.Fallo<string>("La confirmación no coincide."));

        await CrearContrasenaAsync();

        _vm.Paso.ShouldBe(PasoDelAsistente.Contrasena);
        _vm.Aviso.Mensaje.ShouldBe("La confirmación no coincide.");
        _vm.Codigo.ShouldBeEmpty();
    }

    [Fact]
    public async Task Continuar_MientrasSeCreaLaContrasena_NoSePuedeRepetirNiVolver()
    {
        await LlegarAsync(PasoDelAsistente.Contrasena);
        var respuesta = new TaskCompletionSource<Resultado<string>>();
        _acceso.AlConfigurar = (_, _, _) => respuesta.Task;

        var enCurso = CrearContrasenaAsync();

        _vm.ContinuarCommand.CanExecute(null).ShouldBeFalse();
        _vm.VolverCommand.CanExecute(null).ShouldBeFalse();

        respuesta.SetResult(Resultado.Exito(AccesoFalso.CodigoGenerado));
        await enCurso;

        _vm.Paso.ShouldBe(PasoDelAsistente.Codigo);
    }

    [Fact]
    public async Task Continuar_SinAnotarElCodigo_NoSePuede()
    {
        await LlegarAsync(PasoDelAsistente.Codigo);

        _vm.ContinuarCommand.CanExecute(null).ShouldBeFalse();

        _vm.CodigoAnotado = true;

        _vm.ContinuarCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task Continuar_ConElCodigoAnotado_LoOlvida()
    {
        await LlegarAsync(PasoDelAsistente.Identidad);

        _vm.Codigo.ShouldBeEmpty();
        _vm.CodigoAnotado.ShouldBeFalse();
    }

    [Fact]
    public async Task AdvertenciaAlCerrar_SoloConElCodigoSinAnotar()
    {
        await LlegarAsync(PasoDelAsistente.Contrasena);
        _vm.AdvertenciaAlCerrar.ShouldBeNull();

        await CrearContrasenaAsync();
        _vm.AdvertenciaAlCerrar.ShouldBe(
            "Todavía no ha anotado el código de recuperación y no se volverá a mostrar. Si sigue, podrá generar otro " +
            "en Ajustes, en Seguridad.");

        _vm.CodigoAnotado = true;
        _vm.AdvertenciaAlCerrar.ShouldBeNull();
    }

    [Fact]
    public async Task CrearContrasena_SiFallaLaCargaDeLaMarca_IgualMuestraElCodigo()
    {
        await LlegarAsync(PasoDelAsistente.Contrasena);
        _acceso.AlConfigurar = (_, _, _) =>
        {
            _configuracion.Identidad = null!;
            return Task.FromResult(Resultado.Exito(AccesoFalso.CodigoGenerado));
        };

        await Should.ThrowAsync<NullReferenceException>(CrearContrasenaAsync);

        _vm.Paso.ShouldBe(PasoDelAsistente.Codigo);
        _vm.Codigo.ShouldBe(AccesoFalso.CodigoGenerado);
    }

    [Fact]
    public async Task CrearContrasena_CargaLaMarca()
    {
        await LlegarAsync(PasoDelAsistente.Codigo);

        _marca.Nombre.ShouldBe(Nombre);

        await LlegarAsync(PasoDelAsistente.Identidad);

        _marca.Iniciales.ShouldBe("MU");
    }

    [Fact]
    public async Task Volver_DesdeLaContrasena_OlvidaLoEscrito()
    {
        await LlegarAsync(PasoDelAsistente.Contrasena);
        _vm.Contrasena = Clave;
        _vm.Confirmacion = Clave;

        _vm.VolverCommand.Execute(null);

        _vm.Contrasena.ShouldBeEmpty();
        _vm.Confirmacion.ShouldBeEmpty();
        _vm.NombreNegocio.ShouldBe(Nombre);
    }
}
