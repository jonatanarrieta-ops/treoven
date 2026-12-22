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
    public async Task Elegir_UnaQueYaSeAbrio_NoLaVuelveACargar()
    {
        await _vm.ElegirCommand.ExecuteAsync(_vm.Pestanas[2]);
        ((ListasViewModel)_vm.Pestanas[2].Seccion).NombreNuevo = "Neq";

        await _vm.ElegirCommand.ExecuteAsync(_vm.Pestanas[1]);
        await _vm.ElegirCommand.ExecuteAsync(_vm.Pestanas[2]);

        _vm.Actual.Nombre.ShouldBe("Listas");
        _listas.Lecturas.ShouldBe(1);
        ((ListasViewModel)_vm.Actual.Seccion).NombreNuevo.ShouldBe("Neq");
    }

    [Fact]
    public async Task Elegir_SiLaPrimeraCargaFallo_LaIntentaDeNuevo()
    {
        _listas.Espera = Task.FromException(new InvalidOperationException("No se pudo leer."));
        await Should.ThrowAsync<InvalidOperationException>(() => _vm.ElegirCommand.ExecuteAsync(_vm.Pestanas[2]));
        _listas.Espera = Task.CompletedTask;

        await _vm.ElegirCommand.ExecuteAsync(_vm.Pestanas[2]);

        _listas.Lecturas.ShouldBe(2);
        ((ListasViewModel)_vm.Actual.Seccion).Elementos.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Elegir_OtraMientrasLaPrimeraCarga_QuedaLaSegunda()
    {
        var espera = new TaskCompletionSource();
        _listas.Espera = espera.Task;
        var primera = _vm.ElegirCommand.ExecuteAsync(_vm.Pestanas[2]);

        await _vm.ElegirCommand.ExecuteAsync(_vm.Pestanas[4]);

        primera.IsCompleted.ShouldBeFalse();
        _vm.Actual.Nombre.ShouldBe("Respaldos");
        ((RespaldosViewModel)_vm.Actual.Seccion).Respaldos.Count.ShouldBe(2);

        espera.SetResult();
        await primera;

        _vm.Actual.Nombre.ShouldBe("Respaldos");
        _respaldos.Lecturas.ShouldBe(1);
        _listas.Lecturas.ShouldBe(1);
    }
}
