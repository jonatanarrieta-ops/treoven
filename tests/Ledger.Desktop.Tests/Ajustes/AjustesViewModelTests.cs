using Ledger.Desktop.Ajustes;
using Ledger.Desktop.Common;
using Ledger.Desktop.Respaldos;
using Ledger.Desktop.Tests.Dobles;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ledger.Desktop.Tests.Ajustes;

public sealed class AjustesViewModelTests
{
    private readonly ListasFalsas _listas = new();
    private readonly RespaldosFalsos _respaldos = new();
    private readonly AjustesViewModel _vm;

    public AjustesViewModelTests()
    {
        var configuracion = new ConfiguracionFalsa();
        var dialogos = new DialogosFalsos();
        var marca = new MarcaDelNegocio(configuracion, new TemaFalso(), NullLogger<MarcaDelNegocio>.Instance);
        _vm = new AjustesViewModel(
            new NegocioViewModel(configuracion, marca, new LogoViewModel(marca, dialogos), new DatosDelReciboViewModel()),
            new ColoresViewModel(marca),
            new ListasViewModel(_listas, dialogos),
            new SeguridadViewModel(new AccesoFalso()),
            new RespaldosViewModel(_respaldos, dialogos, new SistemaFalso(), TimeProvider.System));
    }

    [Fact]
    public void Pestanas_SonCincoEnOrden()
    {
        _vm.Pestanas.Select(p => p.Nombre).ShouldBe(["Negocio", "Colores", "Listas", "Seguridad", "Respaldos"]);
        _vm.Actual.ShouldBe(_vm.Pestanas[0]);
    }

    [Fact]
    public async Task Elegir_CargaSoloEsaSeccion()
    {
        await _vm.ElegirCommand.ExecuteAsync(_vm.Pestanas[2]);

        _vm.Actual.Nombre.ShouldBe("Listas");
        _listas.Lecturas.ShouldBe(1);
        _respaldos.Lecturas.ShouldBe(0);
    }

    // Volver a leerla borraría lo que se esté escribiendo en ella.
    [Fact]
    public async Task Elegir_LaActual_NoLaVuelveACargar()
    {
        await _vm.ElegirCommand.ExecuteAsync(_vm.Pestanas[2]);

        await _vm.ElegirCommand.ExecuteAsync(_vm.Pestanas[2]);

        _listas.Lecturas.ShouldBe(1);
    }
}
