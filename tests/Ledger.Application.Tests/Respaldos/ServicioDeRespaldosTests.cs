using Ledger.Application.Respaldos;
using Ledger.Application.Seguridad;
using Ledger.Application.Tests.Dobles;
using Ledger.Domain.Common;

namespace Ledger.Application.Tests.Respaldos;

public sealed class ServicioDeRespaldosTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "Ledger.Pruebas", Guid.NewGuid().ToString("N"));
    private readonly AlmacenFalso _almacen;
    private readonly RelojFijo _reloj = new(new DateTime(2026, 12, 2, 15, 30, 0));
    private readonly UltimoRegistroFalso _ultimoRegistro = new();
    private readonly ServicioDeRespaldos _servicio;

    public ServicioDeRespaldosTests()
    {
        Directory.CreateDirectory(_carpeta);
        _almacen = new AlmacenFalso(Path.Combine(_carpeta, "respaldos"));
        _servicio = new ServicioDeRespaldos(_almacen, new AccesoFalso(), _ultimoRegistro, _reloj);
    }

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Automatico_SoloUnoPorDia()
    {
        (await _servicio.CrearAutomaticoSiFaltaAsync(Cancelacion)).Valor.ShouldBeTrue();
        (await _servicio.CrearAutomaticoSiFaltaAsync(Cancelacion)).Valor.ShouldBeFalse();

        _almacen.Creados.Single().ShouldEndWith("respaldo-automatico-2026-12-02.zip");
    }

    [Fact]
    public async Task Automatico_UnAnoDeUsoDiario_ConservaUnoPorMesYLosDeLosUltimosDias()
    {
        for (var dia = new DateTime(2025, 12, 1, 9, 0, 0); dia <= new DateTime(2026, 12, 2, 9, 0, 0); dia = dia.AddDays(1))
        {
            _reloj.Ahora = dia;
            await _servicio.CrearAutomaticoSiFaltaAsync(Cancelacion);
        }

        var quedan = await _servicio.ListarAsync(Cancelacion);
        quedan.Count.ShouldBeLessThanOrEqualTo(
            ConservacionDeRespaldos.Diarios + ConservacionDeRespaldos.Semanales + ConservacionDeRespaldos.Mensuales);
        quedan.Take(ConservacionDeRespaldos.Diarios).Select(r => r.Fecha.Day).ShouldBe([2, 1, 30, 29, 28, 27, 26]);
        quedan.Select(r => (r.Fecha.Year, r.Fecha.Month)).Distinct().Count().ShouldBe(ConservacionDeRespaldos.Mensuales);
    }

    [Fact]
    public async Task Automatico_QueNoPasaLaRevision_SeDescartaSinBorrarNingunoAnterior()
    {
        await _almacen.CrearAsync(Path.Combine(_almacen.CarpetaPropia, "respaldo-antes-de-restaurar-2026-10-01_0800.zip"), Cancelacion);
        for (int dia = 1; dia <= 10; dia++)
        {
            await _almacen.CrearAsync(Path.Combine(_almacen.CarpetaPropia, $"respaldo-automatico-2026-11-{dia:00}.zip"), Cancelacion);
        }

        var sanos = await _servicio.ListarAsync(Cancelacion);
        _almacen.Danado = true;

        (await _servicio.CrearAutomaticoSiFaltaAsync(Cancelacion)).EsExitoso.ShouldBeFalse();

        (await _servicio.ListarAsync(Cancelacion)).ShouldBe(sanos);
        sanos.Count.ShouldBe(11);

        // Al volver a abrir el mismo día se intenta y se avisa otra vez.
        (await _servicio.CrearAutomaticoSiFaltaAsync(Cancelacion)).EsExitoso.ShouldBeFalse();
    }

    [Theory]
    [MemberData(nameof(ProblemasDeDisco))]
    public async Task Automatico_SiElDiscoNoDejaRevisarlo_LoBorraYSeVuelveAHacer(Exception problema)
    {
        _almacen.FallaAlValidar = problema;

        (await Should.ThrowAsync<Exception>(() => _servicio.CrearAutomaticoSiFaltaAsync(Cancelacion))).ShouldBeSameAs(problema);
        (await _servicio.ListarAsync(Cancelacion)).ShouldBeEmpty();

        _almacen.FallaAlValidar = null;
        (await _servicio.CrearAutomaticoSiFaltaAsync(Cancelacion)).Valor.ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(ProblemasDeDisco))]
    public async Task Automatico_SiFallaUnaVez_LoVuelveAIntentar(Exception problema)
    {
        _almacen.FallaAlCrear = problema;
        _almacen.FallasAlCrear = 1;

        (await _servicio.CrearAutomaticoSiFaltaAsync(Cancelacion)).Valor.ShouldBeTrue();

        _almacen.Creados.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Automatico_BorraLasCopiasDeSeguridadViejasYNuncaLasManuales()
    {
        for (int dia = 1; dia <= 5; dia++)
        {
            await _almacen.CrearAsync(Path.Combine(_almacen.CarpetaPropia, $"respaldo-antes-de-restaurar-2026-11-{dia:00}_0800.zip"), Cancelacion);
            await _almacen.CrearAsync(Path.Combine(_almacen.CarpetaPropia, $"respaldo-antes-de-actualizar-2026-11-{dia:00}_0800.zip"), Cancelacion);
            await _almacen.CrearAsync(Path.Combine(_almacen.CarpetaPropia, $"Ledger-respaldo-2024-11-{dia:00}_0800.zip"), Cancelacion);
        }

        await _servicio.CrearAutomaticoSiFaltaAsync(Cancelacion);

        var quedan = await _servicio.ListarAsync(Cancelacion);
        quedan.Count(r => r.Tipo == TipoDeRespaldo.AntesDeRestaurar).ShouldBe(ConservacionDeRespaldos.CopiasDeSeguridad);
        quedan.Count(r => r.Tipo == TipoDeRespaldo.AntesDeActualizar).ShouldBe(ConservacionDeRespaldos.CopiasDeSeguridad);
        quedan.Count(r => r.Tipo == TipoDeRespaldo.Manual).ShouldBe(5);
        quedan.ShouldNotContain(r => r.Nombre == "respaldo-antes-de-restaurar-2026-11-02_0800.zip");
    }

    [Fact]
    public async Task Manual_QueNoPasaLaRevision_AvisaDelDano()
    {
        _almacen.Danado = true;

        var resultado = await _servicio.CrearManualAsync(_carpeta, Cancelacion);

        resultado.EsExitoso.ShouldBeFalse();
        resultado.Error!.ShouldContain("daños");
    }

    [Fact]
    public async Task Manual_ConLaBaseDeAhoraDanada_LoDiceSinPrometerQueSeGuardo()
    {
        _almacen.FallaAlCrear = new InvalidDataException("database disk image is malformed");

        var resultado = await _servicio.CrearManualAsync(_carpeta, Cancelacion);

        resultado.Error.ShouldBe(
            "No se pudo hacer el respaldo porque la base de datos está dañada. Conserve los respaldos anteriores y pida ayuda " +
            "técnica antes de seguir registrando datos.");
    }

    [Fact]
    public async Task Manual_CarpetaQueNoExiste_Falla() =>
        (await _servicio.CrearManualAsync(Path.Combine(_carpeta, "no-existe"), Cancelacion)).EsExitoso.ShouldBeFalse();

    [Fact]
    public async Task Manual_LoGuardaEnLaCarpetaElegidaConFechaYHora()
    {
        var resultado = await _servicio.CrearManualAsync(_carpeta, Cancelacion);

        resultado.Valor.ShouldBe(Path.Combine(_carpeta, "Ledger-respaldo-2026-12-02_1530.zip"));
    }

    [Fact]
    public async Task Restaurar_ContrasenaIncorrecta_NoTocaNada()
    {
        string archivo = await CrearArchivoAsync();

        var resultado = await _servicio.RestaurarAsync(archivo, "otra", Cancelacion);

        resultado.Error.ShouldBe("La contraseña no es correcta.");
        resultado.HayQueReiniciar.ShouldBeFalse();
        _almacen.Restaurado.ShouldBeNull();
        _almacen.Creados.ShouldBeEmpty();
    }

    [Fact]
    public async Task Restaurar_GuardaLoActualAntesDeReemplazarlo()
    {
        string archivo = await CrearArchivoAsync();

        (await _servicio.RestaurarAsync(archivo, AccesoFalso.Correcta, Cancelacion)).ShouldBe(FinDeLaRestauracion.Completa);

        _almacen.Creados.Single().ShouldEndWith("respaldo-antes-de-restaurar-2026-12-02_1530.zip");
        _almacen.Restaurado.ShouldBe(archivo);
        _almacen.CreadoAntesDeRestaurar.ShouldBeTrue();
    }

    [Fact]
    public async Task Restaurar_RespaldoDanado_NoTocaNada()
    {
        _almacen.Danado = true;

        var resultado = await _servicio.RestaurarAsync(await CrearArchivoAsync(), AccesoFalso.Correcta, Cancelacion);

        resultado.Error!.ShouldContain("dañado");
        _almacen.Restaurado.ShouldBeNull();
        _almacen.Creados.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(ProblemasDeDisco))]
    public async Task Restaurar_SiNoSePuedeLeerElRespaldo_NoDiceQueEstaDanado(Exception problema)
    {
        _almacen.FallaAlValidar = problema;

        var resultado = await _servicio.RestaurarAsync(await CrearArchivoAsync(), AccesoFalso.Correcta, Cancelacion);

        resultado.Error.ShouldBe(
            "No se pudo leer el respaldo. Revise la memoria y el espacio del computador. Sus datos siguen como estaban.");
        _almacen.Creados.ShouldBeEmpty();
    }

    [Theory]
    [MemberData(nameof(ProblemasDeDisco))]
    public async Task Restaurar_SinEspacioParaLaCopiaDeAntes_NoRestaura(Exception problema)
    {
        _almacen.FallaAlCrear = problema;

        var resultado = await _servicio.RestaurarAsync(await CrearArchivoAsync(), AccesoFalso.Correcta, Cancelacion);

        resultado.Error!.ShouldStartWith("No se pudo restaurar. Sus datos siguen como estaban.");
        _almacen.Restaurado.ShouldBeNull();
    }

    [Theory]
    [MemberData(nameof(ProblemasDeDisco))]
    public async Task Restaurar_ConElDiscoLleno_DiceQueHacer(Exception problema)
    {
        _almacen.FallaAlRestaurar = problema;

        var resultado = await _servicio.RestaurarAsync(await CrearArchivoAsync(), AccesoFalso.Correcta, Cancelacion);

        resultado.Error.ShouldBe(
            "No se pudo restaurar. Sus datos siguen como estaban. Revise que el computador tenga espacio y que ningún otro " +
            "programa esté usando las fotos.");
    }

    [Fact]
    public async Task Restaurar_SiLaBaseDeAhoraNoSePuedeCopiar_NoCulpaAlRespaldo()
    {
        _almacen.FallaAlCrear = new InvalidDataException("database disk image is malformed");

        var resultado = await _servicio.RestaurarAsync(await CrearArchivoAsync(), AccesoFalso.Correcta, Cancelacion);

        resultado.Error.ShouldBe(
            "No se pudo restaurar porque no se pudo guardar antes una copia de lo actual. Sus datos siguen como estaban. " +
            "Pida ayuda técnica.");
        _almacen.Restaurado.ShouldBeNull();
    }

    [Fact]
    public async Task Restaurar_ConFotosDanadasEnElRespaldo_DiceQueNadaCambio()
    {
        _almacen.FallaAlRestaurar = new InvalidDataException("Block length does not match with its complement.");

        var resultado = await _servicio.RestaurarAsync(await CrearArchivoAsync(), AccesoFalso.Correcta, Cancelacion);

        resultado.Error.ShouldBe("Ese respaldo está dañado. Sus datos siguen como estaban.");
    }

    [Fact]
    public async Task Restaurar_SiNoSePudieronDevolverLasFotos_NoDiceQueTodoSigueIgual()
    {
        _almacen.FallaAlRestaurar = new RestauracionAMediasException(new IOException());

        var resultado = await _servicio.RestaurarAsync(await CrearArchivoAsync(), AccesoFalso.Correcta, Cancelacion);

        resultado.HayQueReiniciar.ShouldBeTrue();
        resultado.Error!.ShouldContain("otro programa no dejó devolver las fotos a su sitio");
    }

    [Theory]
    [MemberData(nameof(ProblemasDeDisco))]
    public async Task Manual_SiSeSacaLaUsbDuranteLaRevision_NoHablaDeDanosEnLaBase(Exception problema)
    {
        _almacen.FallaAlValidar = problema;

        var resultado = await _servicio.CrearManualAsync(_carpeta, Cancelacion);

        resultado.Error!.ShouldStartWith("El respaldo se guardó, pero no se pudo revisar.");
        resultado.Error!.ShouldNotContain("daños");
    }

    [Fact]
    public async Task Automatico_ConElRelojAtrasado_NoBorraElRecienCreado()
    {
        for (int mes = 1; mes <= 12; mes++)
        {
            await _almacen.CrearAsync(Path.Combine(_almacen.CarpetaPropia, $"respaldo-automatico-2026-{mes:00}-01.zip"), Cancelacion);
        }

        _reloj.Ahora = new DateTime(2020, 1, 1, 8, 0, 0);
        await _servicio.CrearAutomaticoSiFaltaAsync(Cancelacion);

        (await _servicio.ListarAsync(Cancelacion)).ShouldContain(r => r.Nombre == "respaldo-automatico-2020-01-01.zip");
    }

    // Con la pila gastada, el computador vuelve siempre al mismo día.
    [Fact]
    public async Task Automatico_ConElRelojDeVueltaEnElMismoDia_NoSeConformaConElQueYaHabia()
    {
        await _servicio.CrearAutomaticoSiFaltaAsync(Cancelacion);
        _ultimoRegistro.Momento = _reloj.Ahora.AddHours(3);

        (await _servicio.CrearAutomaticoSiFaltaAsync(Cancelacion)).Valor.ShouldBeTrue();
        _almacen.Creados.Count.ShouldBe(2);

        _reloj.Ahora = _reloj.Ahora.AddHours(4);
        (await _servicio.CrearAutomaticoSiFaltaAsync(Cancelacion)).Valor.ShouldBeFalse();
    }

    public static TheoryData<Exception> ProblemasDeDisco =>
        [new IOException("Espacio en disco insuficiente."), new UnauthorizedAccessException()];

    [Theory]
    [InlineData("respaldo-antes-de-restaurar-2026-12-02_1530-2.zip", TipoDeRespaldo.AntesDeRestaurar)]
    [InlineData("respaldo-automatico-2026-12-02.zip", TipoDeRespaldo.Automatico)]
    [InlineData("respaldo-antes-de-restaurar-2026-12-02_1530.zip", TipoDeRespaldo.AntesDeRestaurar)]
    [InlineData("respaldo-antes-de-actualizar-2026-12-02_1530.zip", TipoDeRespaldo.AntesDeActualizar)]
    [InlineData("Ledger-respaldo-2026-12-02_1530.zip", TipoDeRespaldo.Manual)]
    [InlineData("copia de la tienda.zip", TipoDeRespaldo.Manual)]
    public void Tipo_SaleDelNombre(string nombre, TipoDeRespaldo tipo) =>
        ServicioDeRespaldos.TipoSegunNombre(nombre).ShouldBe(tipo);

    public void Dispose() => Directory.Delete(_carpeta, recursive: true);

    private async Task<string> CrearArchivoAsync()
    {
        string archivo = Path.Combine(_carpeta, "copia.zip");
        await File.WriteAllTextAsync(archivo, "respaldo", Cancelacion);
        return archivo;
    }

    private sealed class AccesoFalso : IServicioDeAcceso
    {
        public const string Correcta = "clave-correcta";

        public Task<Resultado> IniciarSesionAsync(string? contrasena, CancellationToken cancellationToken = default) =>
            Task.FromResult(contrasena == Correcta ? Resultado.Exito() : Resultado.Fallo("La contraseña no es correcta."));

        public Task<Resultado<string>> ConfigurarPrimerUsoAsync(
            string? nombreNegocio, string? contrasena, string? confirmacion, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Resultado> CambiarContrasenaAsync(
            string? actual, string? nueva, string? confirmacion, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Resultado<string>> RecuperarAccesoAsync(
            string? codigo, string? nueva, string? confirmacion, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Resultado<string>> GenerarNuevoCodigoAsync(string? contrasena, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class RelojFijo(DateTime ahora) : TimeProvider
    {
        public DateTime Ahora { get; set; } = ahora;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => new(Ahora, TimeSpan.Zero);
    }
}
