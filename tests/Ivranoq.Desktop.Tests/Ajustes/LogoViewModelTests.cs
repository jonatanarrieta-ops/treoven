using Ivranoq.Desktop.Ajustes;
using Ivranoq.Desktop.Common;
using Ivranoq.Desktop.Tests.Dobles;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ivranoq.Desktop.Tests.Ajustes;

public sealed class LogoViewModelTests : IDisposable
{
    private readonly ImagenDePrueba _imagen = new();
    private readonly ConfiguracionFalsa _configuracion = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly LogoViewModel _vm;

    public LogoViewModelTests() =>
        _vm = new LogoViewModel(
            new MarcaDelNegocio(_configuracion, new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance), _dialogos);

    [Fact]
    public async Task Cambiar_MuestraElLogoElegido()
    {
        _dialogos.Archivo = _imagen.Ruta;

        await _vm.CambiarCommand.ExecuteAsync(null);

        _vm.Marca.TieneLogo.ShouldBeTrue();
        _vm.Aviso.Mensaje.ShouldBe("Logo cambiado. Ya se ve en el menú y en la entrada.");
    }

    [Fact]
    public async Task Cambiar_SiSeCancelaElDialogo_NoHaceNada()
    {
        _configuracion.Identidad = _configuracion.Identidad with { RutaDelLogo = _imagen.Ruta };
        await _vm.Marca.CargarAsync();
        var anterior = _vm.Marca.Logo;
        _dialogos.Archivo = null;

        await _vm.CambiarCommand.ExecuteAsync(null);

        _vm.Marca.Logo.ShouldBeSameAs(anterior);
        _vm.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task Cambiar_SiFalla_Avisa()
    {
        _dialogos.Archivo = _imagen.Ruta;
        _configuracion.ErrorAlCambiarLogo = "El logo es demasiado grande (máximo 10 MB).";

        await _vm.CambiarCommand.ExecuteAsync(null);

        _vm.Aviso.Mensaje.ShouldBe(_configuracion.ErrorAlCambiarLogo);
        _vm.Marca.TieneLogo.ShouldBeFalse();
    }

    [Fact]
    public async Task Quitar_VuelveALasIniciales()
    {
        _configuracion.Identidad = _configuracion.Identidad with { RutaDelLogo = _imagen.Ruta };
        await _vm.Marca.CargarAsync();
        _vm.Marca.TieneLogo.ShouldBeTrue();

        await _vm.QuitarCommand.ExecuteAsync(null);

        _vm.Marca.TieneLogo.ShouldBeFalse();
        _vm.Aviso.Mensaje.ShouldBe("Se quitó el logo. Ahora se ven las iniciales.");
    }

    public void Dispose() => _imagen.Dispose();
}
