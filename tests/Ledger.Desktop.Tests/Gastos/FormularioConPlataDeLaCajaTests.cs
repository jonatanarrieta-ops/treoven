using System.Globalization;
using Ledger.Desktop.Gastos;
using Ledger.Desktop.Tests.Dobles;
using static Ledger.Desktop.Tests.Gastos.GastosFalsos;

namespace Ledger.Desktop.Tests.Gastos;

public sealed class FormularioConPlataDeLaCajaTests
{
    private readonly GastosFalsos _servicio = new();
    private readonly RelojDeGastos _reloj = new();
    private readonly FormularioDeGastoViewModel _formulario;

    public FormularioConPlataDeLaCajaTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _formulario = new FormularioDeGastoViewModel(_servicio, new DialogosFalsos(), _reloj);
    }

    [Fact]
    public async Task Guardar_ConDeCaja_LoEnvia()
    {
        (_formulario.Concepto, _formulario.Valor) = ("Bolsas", "25.000");
        _formulario.DeCaja = true;

        await GuardarAsync();

        _servicio.Creados.ShouldHaveSingleItem().DeCaja.ShouldBeTrue();
        _formulario.DeCaja.ShouldBeFalse();
    }

    [Fact]
    public async Task Nuevo_EmpiezaSinDeCaja()
    {
        _formulario.DeCaja.ShouldBeFalse();
        _formulario.PistaDeCaja.ShouldBe("Se resta de lo que debe haber hoy en el cajón.");

        await _formulario.CorregirAsync(Bolsas with { DeCaja = true });
        await _formulario.ProponerAsync(Agua);

        _formulario.DeCaja.ShouldBeFalse();
        _formulario.PistaDeCaja.ShouldBe("Se resta de lo que debe haber hoy en el cajón.");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Corregir_MuestraSuDeCaja(bool deCaja)
    {
        _formulario.DeCaja = !deCaja;

        await _formulario.CorregirAsync(Bolsas with { DeCaja = deCaja });

        _formulario.DeCaja.ShouldBe(deCaja);
        _formulario.HayCambios.ShouldBeFalse();
    }

    // Cuenta el día en que se registró, no la fecha del gasto.
    [Theory]
    [InlineData(14, 23, 15, "Cambia la cuenta del día en que lo registró, no la de hoy.")]
    [InlineData(15, 0, 1, "Se resta de lo que debe haber hoy en el cajón.")]
    public async Task Corregir_DiceQueCuentaCambia(int dia, int hora, int fecha, string pista)
    {
        await _formulario.CorregirAsync(Bolsas with
        {
            Registrado = new DateTime(2026, 12, dia, hora, 0, 0), Fecha = new DateOnly(2026, 12, fecha),
        });

        _formulario.PistaDeCaja.ShouldBe(pista);
    }

    [Fact]
    public async Task Corregir_ConElProgramaAbiertoAlPasarLaMedianoche_LaPistaDejaDeDecirHoy()
    {
        await _formulario.CorregirAsync(Bolsas with { Registrado = new DateTime(2026, 12, 15, 9, 0, 0) });
        string enPantalla = _formulario.PistaDeCaja;
        _formulario.PropertyChanged += (_, e) =>
            enPantalla = e.PropertyName == nameof(_formulario.PistaDeCaja) ? _formulario.PistaDeCaja : enPantalla;
        _reloj.Ahora = _reloj.Ahora.AddDays(1);

        _formulario.DeCaja = true;

        enPantalla.ShouldBe("Cambia la cuenta del día en que lo registró, no la de hoy.");
    }

    [Fact]
    public async Task CambiarSoloDeCajaAlCorregir_EsUnCambio()
    {
        await _formulario.CorregirAsync(Bolsas with { DeCaja = true });

        _formulario.DeCaja = false;

        _formulario.HayCambios.ShouldBeTrue();
        await GuardarAsync();
        _servicio.Editados.ShouldHaveSingleItem().Datos.DeCaja.ShouldBeFalse();
    }

    private Task GuardarAsync() => _formulario.GuardarCommand.ExecuteAsync(null);
}
