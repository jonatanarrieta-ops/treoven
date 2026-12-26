using Ivranoq.Application.Configuracion;
using Ivranoq.Desktop.Asistente;

namespace Ivranoq.Desktop.Tests.Asistente;

public sealed class AsistentePasosTests : PruebasDelAsistente
{
    [Fact]
    public async Task Inicializar_SinEmpezar_VaAlNombre()
    {
        await _vm.InicializarAsync(EstadoDelAsistente.SinEmpezar);

        _vm.Paso.ShouldBe(PasoDelAsistente.Negocio);
        _vm.Numero.ShouldBe(1);
    }

    [Fact]
    public async Task Inicializar_PorPersonalizar_VaALogoYColores()
    {
        await _vm.InicializarAsync(EstadoDelAsistente.PorPersonalizar);

        _vm.Paso.ShouldBe(PasoDelAsistente.Identidad);
        _vm.Numero.ShouldBe(3);
    }

    [Fact]
    public async Task Continuar_SinNombre_AvisaYNoAvanza()
    {
        await _vm.InicializarAsync(EstadoDelAsistente.SinEmpezar);
        _vm.NombreNegocio = "   ";

        await ContinuarAsync();

        _vm.Paso.ShouldBe(PasoDelAsistente.Negocio);
        _vm.Aviso.EstaVisible.ShouldBeTrue();
        _vm.Aviso.Mensaje.ShouldBe("Escriba el nombre del negocio.");
    }

    [Theory]
    [InlineData(PasoDelAsistente.Negocio)]
    [InlineData(PasoDelAsistente.Codigo)]
    public async Task Volver_AlPrincipioOConElCodigo_NoSePuede(PasoDelAsistente paso)
    {
        await LlegarAsync(paso);

        _vm.VolverCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task Volver_DesdeLogoYColores_NoSePuede()
    {
        await LlegarAsync(PasoDelAsistente.Identidad);

        _vm.VolverCommand.CanExecute(null).ShouldBeFalse();
    }

    [Theory]
    [InlineData(PasoDelAsistente.Contrasena, PasoDelAsistente.Negocio)]
    [InlineData(PasoDelAsistente.TipoDeTienda, PasoDelAsistente.Identidad)]
    [InlineData(PasoDelAsistente.Recibo, PasoDelAsistente.TipoDeTienda)]
    public async Task Volver_VaAlPasoAnterior(PasoDelAsistente desde, PasoDelAsistente hasta)
    {
        await LlegarAsync(desde);

        _vm.VolverCommand.CanExecute(null).ShouldBeTrue();
        _vm.VolverCommand.Execute(null);

        _vm.Paso.ShouldBe(hasta);
    }

    [Fact]
    public async Task Pasos_SenalanLosHechosElActualYLosPendientes()
    {
        await LlegarAsync(PasoDelAsistente.Identidad);

        _vm.Pasos.Select(p => p.Estado).ShouldBe(
        [
            EstadoDelPaso.Hecho, EstadoDelPaso.Hecho, EstadoDelPaso.Actual, EstadoDelPaso.Pendiente,
            EstadoDelPaso.Pendiente,
        ]);
    }
}
