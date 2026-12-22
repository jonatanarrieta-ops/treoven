using System.Globalization;
using Ledger.Desktop.Respaldos;
using Ledger.Desktop.Tests.Dobles;

namespace Ledger.Desktop.Tests.Respaldos;

public sealed class RespaldosViewModelTests
{
    private readonly RespaldosFalsos _servicio = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly SistemaFalso _sistema = new();
    private readonly RespaldosViewModel _vm;

    public RespaldosViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _vm = new RespaldosViewModel(_servicio, _dialogos, _sistema, new RelojFijo(new DateTime(2026, 12, 2, 18, 0, 0)));
    }

    [Fact]
    public async Task Cargar_MuestraElUltimoYCuandoFue()
    {
        await _vm.CargarAsync();

        _vm.UltimoRespaldo.ShouldBe("2 de diciembre");
        _vm.CuandoFueElUltimo.ShouldBe("Hace 3 horas");
        _vm.CantidadDeRespaldos.ShouldBe("2 respaldos");
        _vm.Respaldos[0].Tipo.ShouldBe("Automático");
    }

    [Fact]
    public async Task Restaurar_SiNoConfirma_NoPideContrasenaNiRestaura()
    {
        await _vm.CargarAsync();
        _dialogos.Confirmar = false;

        await _vm.RestaurarCommand.ExecuteAsync(_vm.Respaldos[0]);

        _dialogos.Preguntas.ShouldBe(1);
        _servicio.Restaurado.ShouldBeNull();
    }

    [Fact]
    public async Task Restaurar_ContrasenaIncorrecta_AvisaYNoReinicia()
    {
        await _vm.CargarAsync();
        _dialogos.ContrasenaEscrita = "otra";

        await _vm.RestaurarCommand.ExecuteAsync(_vm.Respaldos[0]);

        _vm.Aviso.Mensaje.ShouldBe("La contraseña no es correcta.");
        _sistema.Reiniciado.ShouldBeFalse();
    }

    [Fact]
    public async Task Restaurar_ConLaContrasena_RestauraYReinicia()
    {
        await _vm.CargarAsync();
        _dialogos.ContrasenaEscrita = RespaldosFalsos.Correcta;

        await _vm.RestaurarCommand.ExecuteAsync(_vm.Respaldos[0]);

        _servicio.Restaurado.ShouldBe(_vm.Respaldos[0].Ruta);
        _sistema.Reiniciado.ShouldBeTrue();
    }

    [Fact]
    public async Task HacerRespaldo_AvisaHastaQueSeVuelveALaSeccion()
    {
        await _vm.HacerRespaldoCommand.ExecuteAsync(null);

        _vm.Aviso.Mensaje.ShouldBe("Respaldo listo. Quedó guardado en la carpeta de respaldos del programa.");
        _vm.Aviso.EstaVisible.ShouldBeTrue();
        _vm.Respaldos.Count.ShouldBe(2);

        await _vm.CargarAsync();

        _vm.Aviso.EstaVisible.ShouldBeFalse();
    }

    [Theory]
    [InlineData(500, "1 KB")]
    [InlineData(300_000, "292 KB")]
    [InlineData(52_428_800, "50,0 MB")]
    public void Tamano_EnKbOMb(long bytes, string esperado) => RespaldosViewModel.Tamano(bytes).ShouldBe(esperado);

    private sealed class RelojFijo(DateTime ahora) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(ahora, TimeSpan.Zero);
    }
}
