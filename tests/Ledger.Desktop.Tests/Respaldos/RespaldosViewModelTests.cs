using System.Globalization;
using Ledger.Application.Respaldos;
using Ledger.Desktop.Common;
using Ledger.Desktop.Respaldos;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Common;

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

    [Theory]
    [InlineData(500, "1 KB")]
    [InlineData(300_000, "292 KB")]
    [InlineData(52_428_800, "50,0 MB")]
    public void Tamano_EnKbOMb(long bytes, string esperado) => RespaldosViewModel.Tamano(bytes).ShouldBe(esperado);

    private sealed class RespaldosFalsos : IServicioDeRespaldos
    {
        public const string Correcta = "clave";

        public string? Restaurado { get; private set; }

        public string CarpetaPropia => @"C:\datos\respaldos";

        public Task<Resultado<bool>> CrearAutomaticoSiFaltaAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Resultado.Exito(false));

        public Task<Resultado<string>> CrearManualAsync(string? carpeta, CancellationToken cancellationToken = default) =>
            Task.FromResult(Resultado.Exito(carpeta ?? string.Empty));

        public Task<IReadOnlyList<RespaldoResumen>> ListarAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<RespaldoResumen>>(
            [
                new(@"C:\datos\respaldos\respaldo-automatico-2026-12-02.zip", "respaldo-automatico-2026-12-02.zip", new DateTime(2026, 12, 2, 15, 0, 0), TipoDeRespaldo.Automatico, 2_000_000),
                new(@"C:\datos\respaldos\respaldo-automatico-2026-12-01.zip", "respaldo-automatico-2026-12-01.zip", new DateTime(2026, 12, 1, 9, 0, 0), TipoDeRespaldo.Automatico, 1_900_000),
            ]);

        public Task<Resultado> RestaurarAsync(string? archivo, string? contrasena, CancellationToken cancellationToken = default)
        {
            if (contrasena != Correcta)
            {
                return Task.FromResult(Resultado.Fallo("La contraseña no es correcta."));
            }

            Restaurado = archivo;
            return Task.FromResult(Resultado.Exito());
        }
    }

    private sealed class SistemaFalso : IAccionesDelSistema
    {
        public bool Reiniciado { get; private set; }

        public void AbrirCarpeta(string carpeta)
        {
        }

        public void Reiniciar() => Reiniciado = true;
    }

    private sealed class RelojFijo(DateTime ahora) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(ahora, TimeSpan.Zero);
    }
}
