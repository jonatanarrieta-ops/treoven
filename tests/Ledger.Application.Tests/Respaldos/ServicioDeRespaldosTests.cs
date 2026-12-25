using Ledger.Application.Respaldos;
using Ledger.Application.Seguridad;
using Ledger.Domain.Common;

namespace Ledger.Application.Tests.Respaldos;

public sealed class ServicioDeRespaldosTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "Ledger.Pruebas", Guid.NewGuid().ToString("N"));
    private readonly AlmacenFalso _almacen;
    private readonly RelojFijo _reloj = new(new DateTime(2026, 12, 2, 15, 30, 0));
    private readonly ServicioDeRespaldos _servicio;

    public ServicioDeRespaldosTests()
    {
        Directory.CreateDirectory(_carpeta);
        _almacen = new AlmacenFalso(Path.Combine(_carpeta, "respaldos"));
        _servicio = new ServicioDeRespaldos(_almacen, new AccesoFalso(), _reloj);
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
    public async Task Automatico_QueNoPasaLaRevision_NoBorraNingunoAnterior()
    {
        await _almacen.CrearAsync(Path.Combine(_almacen.CarpetaPropia, "respaldo-antes-de-restaurar-2026-10-01_0800.zip"), Cancelacion);
        for (int dia = 1; dia <= 10; dia++)
        {
            await _almacen.CrearAsync(Path.Combine(_almacen.CarpetaPropia, $"respaldo-automatico-2026-11-{dia:00}.zip"), Cancelacion);
        }

        _almacen.Danado = true;

        var resultado = await _servicio.CrearAutomaticoSiFaltaAsync(Cancelacion);

        resultado.EsExitoso.ShouldBeFalse();
        (await _servicio.ListarAsync(Cancelacion)).Count.ShouldBe(12);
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

        resultado.EsExitoso.ShouldBeFalse();
        _almacen.Restaurado.ShouldBeNull();
        _almacen.Creados.ShouldBeEmpty();
    }

    [Fact]
    public async Task Restaurar_GuardaLoActualAntesDeReemplazarlo()
    {
        string archivo = await CrearArchivoAsync();

        (await _servicio.RestaurarAsync(archivo, AccesoFalso.Correcta, Cancelacion)).EsExitoso.ShouldBeTrue();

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

        resultado.Valor.ShouldBe(FinDeLaRestauracion.FaltaDevolverLasFotos);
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

    private sealed class AlmacenFalso(string carpeta) : IAlmacenDeRespaldos
    {
        private readonly Dictionary<string, DateTime> _archivos = [];

        public List<string> Creados { get; } = [];

        public string? Restaurado { get; private set; }

        public bool CreadoAntesDeRestaurar { get; private set; }

        public string CarpetaPropia => carpeta;

        public Task<string> CrearAsync(string archivoZip, CancellationToken cancellationToken)
        {
            if (FallaAlCrear is not null)
            {
                throw FallaAlCrear;
            }

            Creados.Add(archivoZip);
            string momento = System.Text.RegularExpressions.Regex.Match(Path.GetFileName(archivoZip), @"\d{4}-\d{2}-\d{2}(_\d{4})?").Value;
            _archivos[archivoZip] = DateTime.ParseExact(
                momento, ["yyyy-MM-dd", "yyyy-MM-dd_HHmm"], System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None);
            return Task.FromResult(archivoZip);
        }

        public bool Danado { get; set; }

        public Exception? FallaAlCrear { get; set; }

        public Exception? FallaAlValidar { get; set; }

        public Exception? FallaAlRestaurar { get; set; }

        public Task<IReadOnlyList<ArchivoDeRespaldo>> ListarAsync(string carpetaDeRespaldos, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ArchivoDeRespaldo>>(
                [.. _archivos.Where(a => a.Key.StartsWith(carpetaDeRespaldos, StringComparison.Ordinal))
                    .Select(a => new ArchivoDeRespaldo(a.Key, a.Value, 100))]);

        public Task<Resultado> ValidarAsync(string archivoZip, CancellationToken cancellationToken) =>
            FallaAlValidar is not null
                ? Task.FromException<Resultado>(FallaAlValidar)
                : Task.FromResult(Danado ? Resultado.Fallo("Ese archivo no es un respaldo de Ledger o está dañado.") : Resultado.Exito());

        public Task RestaurarAsync(string archivoZip, CancellationToken cancellationToken)
        {
            if (FallaAlRestaurar is not null)
            {
                throw FallaAlRestaurar;
            }

            CreadoAntesDeRestaurar = Creados.Count > 0;
            Restaurado = archivoZip;
            return Task.CompletedTask;
        }

        public void Eliminar(string archivoZip) => _archivos.Remove(archivoZip);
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
