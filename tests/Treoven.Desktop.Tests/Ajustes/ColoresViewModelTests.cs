using Microsoft.Extensions.Logging.Abstractions;
using Treoven.Desktop.Ajustes;
using Treoven.Desktop.Common;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Domain.Configuracion;

namespace Treoven.Desktop.Tests.Ajustes;

public sealed class ColoresViewModelTests
{
    private readonly ConfiguracionFalsa _configuracion = new();
    private readonly TemaFalso _tema = new();
    private readonly ColoresViewModel _vm;

    public ColoresViewModelTests() =>
        _vm = new ColoresViewModel(new MarcaDelNegocio(_configuracion, _tema, NullLogger<MarcaDelNegocio>.Instance));

    [Fact]
    public async Task Elegir_AplicaYMarcaLaNueva()
    {
        await _vm.CargarAsync();
        _vm.Opciones.Count.ShouldBe(6);

        await _vm.ElegirCommand.ExecuteAsync(Opcion(Paleta.Vino));

        _tema.UltimaPaleta.ShouldBe(Paleta.Vino);
        Marcadas().ShouldBe([Paleta.Vino]);
        _vm.Aviso.Mensaje.ShouldBe("Colores cambiados.");
    }

    [Fact]
    public async Task Elegir_SiFalla_AvisaYConservaLaAnterior()
    {
        await _vm.CargarAsync();
        _configuracion.ErrorAlCambiarPaleta = "Elija una paleta de colores válida.";

        await _vm.ElegirCommand.ExecuteAsync(Opcion(Paleta.Vino));

        _vm.Aviso.Mensaje.ShouldBe("Elija una paleta de colores válida.");
        _tema.UltimaPaleta.ShouldBeNull();
        Marcadas().ShouldBe([Paleta.Petroleo]);
    }

    private OpcionDePaleta Opcion(Paleta paleta) => _vm.Opciones.Single(o => o.Paleta == paleta);

    private IEnumerable<Paleta> Marcadas() => _vm.Opciones.Where(o => o.EsActual).Select(o => o.Paleta);
}
