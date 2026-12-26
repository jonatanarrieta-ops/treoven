using System.IO;
using Treoven.Desktop.Respaldos;
using Treoven.Desktop.Shell;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Tests.Ventas.Lista;
using Treoven.Domain.Common;

namespace Treoven.Desktop.Tests.Respaldos;

public sealed class RespaldoDelDiaTests
{
    private readonly RespaldosFalsos _servicio = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly RegistroFalso<RespaldoDelDia> _registro = new();
    private readonly RelojFijo _reloj = new(new DateTimeOffset(2026, 12, 15, 18, 0, 0, TimeSpan.FromHours(-5)));
    private readonly BloqueoDelPrograma _bloqueo = new();
    private readonly RespaldoDelDia _respaldo;

    public RespaldoDelDiaTests() => _respaldo = new RespaldoDelDia(_servicio, _dialogos, _bloqueo, _reloj, _registro);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SiSaleBienOYaEstaba_NoInterrumpe(bool creado)
    {
        _servicio.Automatico = () => Resultado.Exito(creado);

        await HacerAsync();

        _servicio.AutomaticosPedidos.ShouldBe(1);
        _dialogos.UltimoAviso.ShouldBeNull();
    }

    [Fact]
    public async Task SiNoSePudoHacer_LoDiceYDondeSeGuardan()
    {
        _servicio.Automatico = () => throw new IOException("Espacio en disco insuficiente.");

        await HacerAsync();

        _dialogos.UltimoAviso.ShouldBe(
            "No se pudo hacer el respaldo de hoy. Revise que el computador tenga espacio.\n\n" +
            $"Los respaldos se guardan en:\n{_servicio.CarpetaPropia}");
        _registro.Errores.Single().ShouldBeOfType<IOException>();
    }

    [Fact]
    public async Task SiLaBaseEstaDanada_PideAyudaTecnica()
    {
        _servicio.Automatico = () => Resultado.Fallo<bool>("Está dañado.");

        await HacerAsync();

        _dialogos.UltimoAviso!.ShouldContain("encontró daños");
        _registro.Errores.Count.ShouldBe(1);
    }

    [Fact]
    public async Task ConElProgramaAbiertoVariosDias_HaceUnoCadaDia()
    {
        await HacerAsync();
        _reloj.Ahora = _reloj.Ahora.AddHours(5);
        await HacerAsync();
        _servicio.AutomaticosPedidos.ShouldBe(1);

        _reloj.Ahora = _reloj.Ahora.AddHours(1);
        await HacerAsync();
        await HacerAsync();

        _servicio.AutomaticosPedidos.ShouldBe(2);
    }

    [Fact]
    public async Task SiElAnteriorNoHaTerminado_NoEmpiezaOtro()
    {
        using var termina = new ManualResetEventSlim();
        _servicio.Automatico = () =>
        {
            termina.Wait(TestContext.Current.CancellationToken);
            return Resultado.Exito(true);
        };
        var primero = HacerAsync();
        _reloj.Ahora = _reloj.Ahora.AddDays(1);

        var segundo = HacerAsync();
        termina.Set();
        await Task.WhenAll(primero, segundo);
        _servicio.AutomaticosPedidos.ShouldBe(1);

        await HacerAsync();
        _servicio.AutomaticosPedidos.ShouldBe(2);
    }

    [Fact]
    public async Task MientrasSeRestaura_EsperaYLoHaceDespues()
    {
        _bloqueo.Activar("Restaurando el respaldo…");
        await HacerAsync();
        _servicio.AutomaticosPedidos.ShouldBe(0);

        _bloqueo.Quitar();
        await HacerAsync();

        _servicio.AutomaticosPedidos.ShouldBe(1);
    }

    [Fact]
    public async Task SiNadieHaCerradoElAviso_SigueHaciendoRespaldosSinAmontonarAvisos()
    {
        var cierraElAviso = new TaskCompletionSource();
        _dialogos.Respuesta = cierraElAviso.Task;
        _servicio.Automatico = () => throw new IOException();
        var primero = HacerAsync();
        SpinWait.SpinUntil(() => _dialogos.Avisos == 1, TimeSpan.FromSeconds(10)).ShouldBeTrue();

        _reloj.Ahora = _reloj.Ahora.AddDays(1);
        await HacerAsync().WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        (_servicio.AutomaticosPedidos, _dialogos.Avisos).ShouldBe((2, 1));
        cierraElAviso.SetResult();
        await primero;
    }

    [Fact]
    public async Task SiAlRespaldoSiguienteLeVaPeor_LoDiceAlCerrarElAviso()
    {
        var cierraElAviso = new TaskCompletionSource();
        _dialogos.Respuesta = cierraElAviso.Task;
        _servicio.Automatico = () => throw new IOException();
        var primero = HacerAsync();
        SpinWait.SpinUntil(() => _dialogos.Avisos == 1, TimeSpan.FromSeconds(10)).ShouldBeTrue();
        _servicio.Automatico = () => Resultado.Fallo<bool>("Está dañado.");
        _reloj.Ahora = _reloj.Ahora.AddDays(1);
        await HacerAsync().WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        cierraElAviso.SetResult();
        await primero.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        _dialogos.Avisos.ShouldBe(2);
        _dialogos.UltimoAviso!.ShouldContain("encontró daños");
    }

    private Task HacerAsync() => _respaldo.HacerSiCambioElDiaAsync();
}
