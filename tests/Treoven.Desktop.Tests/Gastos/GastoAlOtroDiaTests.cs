using Treoven.Desktop.Gastos;
using Treoven.Desktop.Tests.Dobles;
using static Treoven.Desktop.Tests.Gastos.GastosFalsos;

namespace Treoven.Desktop.Tests.Gastos;

public sealed class GastoAlOtroDiaTests
{
    private readonly RelojConCronometro _reloj = new();
    private readonly FormularioDeGastoViewModel _formulario;

    public GastoAlOtroDiaTests() =>
        _formulario = new FormularioDeGastoViewModel(new GastosFalsos(), new DialogosFalsos(), _reloj);

    [Fact]
    public void ElFormularioEnBlancoTomaLaFechaNueva()
    {
        _formulario.DeCaja = true;
        _reloj.Ahora = _reloj.Ahora.AddDays(1);

        _formulario.ProponerLaFechaDeHoy();

        _formulario.Fecha.ShouldBe(new DateTime(2026, 12, 16));
        _formulario.DeCaja.ShouldBeTrue();
        _formulario.HayCambios.ShouldBeFalse();
    }

    // La ventana pudo quedar activa toda la noche, y entonces nada avisa que cambió el día.
    [Theory]
    [InlineData(nameof(FormularioDeGastoViewModel.Concepto))]
    [InlineData(nameof(FormularioDeGastoViewModel.Valor))]
    [InlineData(nameof(FormularioDeGastoViewModel.Proveedor))]
    [InlineData(nameof(FormularioDeGastoViewModel.Nota))]
    public void EmpezarAEscribirTambienTomaLaFechaNueva(string campo)
    {
        _reloj.Ahora = _reloj.Ahora.AddDays(1);

        typeof(FormularioDeGastoViewModel).GetProperty(campo)!.SetValue(_formulario, "1");

        _formulario.Fecha.ShouldBe(new DateTime(2026, 12, 16));
    }

    [Theory]
    [InlineData("fecha elegida")]
    [InlineData("ya hay algo escrito")]
    [InlineData("corrigiendo")]
    [InlineData("fijo propuesto")]
    public async Task LoQueLaPersonaPusoNoSeToca(string caso)
    {
        switch (caso)
        {
            case "fecha elegida":
                _formulario.Fecha = new DateTime(2026, 12, 14);
                _formulario.Fecha = new DateTime(2026, 12, 15);
                break;
            case "ya hay algo escrito":
                _formulario.Concepto = "Bolsas";
                break;
            case "corrigiendo":
                await _formulario.CorregirAsync(Variable("Luz", 15, 95_000m));
                break;
            default:
                await _formulario.ProponerAsync(Agua with { Fecha = new DateOnly(2026, 12, 15) });
                break;
        }

        _reloj.Ahora = _reloj.Ahora.AddDays(1);
        _formulario.ProponerLaFechaDeHoy();
        _formulario.Valor = "1.000";

        _formulario.Fecha.ShouldBe(new DateTime(2026, 12, 15));
    }
}
