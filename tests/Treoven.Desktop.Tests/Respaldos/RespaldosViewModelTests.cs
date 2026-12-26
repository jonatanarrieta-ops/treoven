using System.Globalization;
using Treoven.Application.Respaldos;
using Treoven.Desktop.Respaldos;
using Treoven.Desktop.Shell;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Domain.Common;

namespace Treoven.Desktop.Tests.Respaldos;

public sealed class RespaldosViewModelTests
{
    private readonly RespaldosFalsos _servicio = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly SistemaFalso _sistema = new();
    private readonly BloqueoDelPrograma _bloqueo = new();
    private readonly RespaldosViewModel _vm;

    public RespaldosViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _vm = new RespaldosViewModel(_servicio, _dialogos, _sistema, _bloqueo, new RelojFijo(new DateTime(2026, 12, 2, 18, 0, 0)));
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
    public async Task Cargar_SinRespaldos_DiceCuandoSeHacen()
    {
        _servicio.SinRespaldos = true;

        await _vm.CargarAsync();

        _vm.CuandoFueElUltimo.ShouldBe("Se hace uno solo cada día");
    }

    [Theory]
    [InlineData("2026-12-01T09:00", "2026-12-02T07:00", "Hace 22 horas")]
    [InlineData("2026-12-01T09:00", "2026-12-02T10:00", "Ayer")]
    [InlineData("2026-11-30T08:00", "2026-12-02T07:00", "Hace 2 días")]
    [InlineData("2026-11-30T08:00", "2026-12-02T09:00", "Hace 2 días")]
    [InlineData("2026-11-29T23:00", "2026-12-02T07:00", "Hace 3 días")]
    public async Task CuandoFueElUltimo_CuentaDiasDeCalendario(string respaldo, string ahora, string esperado)
    {
        _servicio.UltimoAutomatico = DateTime.Parse(respaldo, CultureInfo.InvariantCulture);
        var reloj = new RelojFijo(DateTime.Parse(ahora, CultureInfo.InvariantCulture));
        var vm = new RespaldosViewModel(_servicio, _dialogos, _sistema, _bloqueo, reloj);

        await vm.CargarAsync();

        vm.CuandoFueElUltimo.ShouldBe(esperado);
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
    public async Task Restaurar_DiceConQueContrasenaEntraraDespues()
    {
        await _vm.CargarAsync();
        _dialogos.Confirmar = false;

        await _vm.RestaurarCommand.ExecuteAsync(_vm.Respaldos[0]);

        _dialogos.UltimoMensaje!.ShouldNotContain("..");
        _dialogos.UltimoMensaje!.ShouldEndWith(
            "Después entrará con la contraseña que tenía el día de ese respaldo; el código de recuperación también será el de ese día.");
    }

    [Fact]
    public async Task Restaurar_AvisaQueSePierdeLaVentaSinCobrar()
    {
        await _vm.CargarAsync();
        _dialogos.Confirmar = false;

        await _vm.RestaurarCommand.ExecuteAsync(_vm.Respaldos[0]);

        _dialogos.UltimoMensaje!.ShouldContain("Si hay una venta sin cobrar en Vender, se pierde.");
    }

    [Fact]
    public async Task Restaurar_BloqueaElProgramaHastaQueSeReinicia()
    {
        var pendiente = new TaskCompletionSource<FinDeLaRestauracion>();
        _servicio.Restauracion = pendiente.Task;
        _dialogos.ContrasenaEscrita = RespaldosFalsos.Correcta;
        _dialogos.AlPreguntar = () => _bloqueo.EstaActivo.ShouldBeFalse();
        await _vm.CargarAsync();

        var restauracion = _vm.RestaurarCommand.ExecuteAsync(_vm.Respaldos[0]);
        _bloqueo.Mensaje.ShouldBe("Restaurando el respaldo…");
        _sistema.Reiniciado.ShouldBeFalse();
        pendiente.SetResult(FinDeLaRestauracion.Completa);
        await restauracion;

        _sistema.Reiniciado.ShouldBeTrue();
        _bloqueo.EstaActivo.ShouldBeTrue();
    }

    [Fact]
    public async Task Restaurar_SiFalla_DejaSeguirUsandoElPrograma()
    {
        _servicio.Restauracion = Task.FromResult(FinDeLaRestauracion.Fallo("No se pudo restaurar."));
        _dialogos.ContrasenaEscrita = RespaldosFalsos.Correcta;
        await _vm.CargarAsync();

        await _vm.RestaurarCommand.ExecuteAsync(_vm.Respaldos[0]);

        _vm.Aviso.Mensaje.ShouldBe("No se pudo restaurar.");
        _bloqueo.EstaActivo.ShouldBeFalse();
        _sistema.Reiniciado.ShouldBeFalse();
    }

    [Fact]
    public async Task Restaurar_ConUnErrorInesperado_DejaSeguirUsandoElPrograma()
    {
        _servicio.Restauracion = Task.FromException<FinDeLaRestauracion>(new InvalidOperationException());
        _dialogos.ContrasenaEscrita = RespaldosFalsos.Correcta;
        await _vm.CargarAsync();

        await Should.ThrowAsync<InvalidOperationException>(() => _vm.RestaurarCommand.ExecuteAsync(_vm.Respaldos[0]));

        _bloqueo.EstaActivo.ShouldBeFalse();
    }

    [Fact]
    public async Task Restaurar_SiFaltaDevolverLasFotos_LoDiceYReinicia()
    {
        _servicio.Restauracion = Task.FromResult(FinDeLaRestauracion.FalloYHayQueReiniciar("No se pudo restaurar el respaldo."));
        _dialogos.ContrasenaEscrita = RespaldosFalsos.Correcta;
        await _vm.CargarAsync();

        await _vm.RestaurarCommand.ExecuteAsync(_vm.Respaldos[0]);

        _dialogos.UltimoAviso.ShouldBe("No se pudo restaurar el respaldo.");
        _sistema.Reiniciado.ShouldBeTrue();
        _bloqueo.EstaActivo.ShouldBeTrue();
    }

    // La base ya cambió: que no se pueda leer la lista de respaldos no es razón para seguir en la de antes.
    [Fact]
    public async Task Restaurar_SiLuegoNoSePuedeLeerLaLista_ReiniciaIgual()
    {
        await _vm.CargarAsync();
        _dialogos.ContrasenaEscrita = RespaldosFalsos.Correcta;
        _servicio.FallaAlListar = new System.IO.IOException();

        await Should.ThrowAsync<System.IO.IOException>(() => _vm.RestaurarCommand.ExecuteAsync(_vm.Respaldos[0]));

        _sistema.Reiniciado.ShouldBeTrue();
        _bloqueo.EstaActivo.ShouldBeTrue();
    }

    [Fact]
    public async Task RestaurarDesdeArchivo_UsaElElegidoYNadaSiNoEligio()
    {
        _dialogos.ContrasenaEscrita = RespaldosFalsos.Correcta;

        await _vm.RestaurarDesdeArchivoCommand.ExecuteAsync(null);
        _dialogos.Preguntas.ShouldBe(0);

        _dialogos.Archivo = @"E:\Ivranoq-respaldo-2026-11-30_1800.zip";
        await _vm.RestaurarDesdeArchivoCommand.ExecuteAsync(null);

        _dialogos.UltimoMensaje!.ShouldContain("del respaldo Ivranoq-respaldo-2026-11-30_1800.zip.");
        _servicio.Restaurado.ShouldBe(_dialogos.Archivo);
        _sistema.Reiniciado.ShouldBeTrue();
    }

    [Fact]
    public async Task GuardarEnCarpeta_LoGuardaEnLaElegidaYNadaSiNoEligio()
    {
        await _vm.GuardarEnCarpetaCommand.ExecuteAsync(null);
        _servicio.CarpetasPedidas.ShouldBeEmpty();
        _vm.Aviso.EstaVisible.ShouldBeFalse();

        _dialogos.Carpeta = @"E:\Respaldos";
        await _vm.GuardarEnCarpetaCommand.ExecuteAsync(null);

        _servicio.CarpetasPedidas.ShouldBe([@"E:\Respaldos"]);
        _vm.Aviso.Mensaje.ShouldBe(
            @"Respaldo guardado en E:\Respaldos. Guárdelo en un lugar seguro, fuera de este computador.");
    }

    [Fact]
    public async Task HacerRespaldo_AvisaYActualizaLaLista()
    {
        await _vm.HacerRespaldoCommand.ExecuteAsync(null);

        _vm.Aviso.EstaVisible.ShouldBeTrue();
        _vm.Aviso.Mensaje.ShouldBe("Respaldo listo. Quedó guardado en la carpeta de respaldos del programa.");
        _servicio.Lecturas.ShouldBe(1);
        _vm.Respaldos.Count.ShouldBe(2);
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
