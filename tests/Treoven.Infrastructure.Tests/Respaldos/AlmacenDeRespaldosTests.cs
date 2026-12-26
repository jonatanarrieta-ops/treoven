using System.IO.Compression;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Treoven.Infrastructure.Almacenamiento;
using Treoven.Infrastructure.Persistencia;
using Treoven.Infrastructure.Respaldos;
using Treoven.Infrastructure.Tests.Persistencia;

namespace Treoven.Infrastructure.Tests.Respaldos;

public sealed class AlmacenDeRespaldosTests : IAsyncLifetime
{
    private readonly RutasDeDatos _rutas =
        new(Path.Combine(Path.GetTempPath(), "Ivranoq.Pruebas", Guid.NewGuid().ToString("N")));

    private FabricaDeContextos _fabrica = null!;
    private CambioDeDatos _cambio = null!;
    private AlmacenDeRespaldos _almacen = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    private string Zip => Path.Combine(_rutas.CarpetaRaiz, "copia.zip");

    public async ValueTask InitializeAsync()
    {
        _fabrica = new FabricaDeContextos(_rutas.ArchivoBaseDeDatos);
        _cambio = new CambioDeDatos(_rutas, NullLogger<CambioDeDatos>.Instance);
        _almacen = new AlmacenDeRespaldos(_rutas, _fabrica, _cambio, NullLogger<AlmacenDeRespaldos>.Instance);
        await new InicializadorBaseDeDatos(_fabrica, _rutas, _cambio, _almacen, TimeProvider.System).InicializarAsync(Cancelacion);
        Directory.CreateDirectory(_rutas.CarpetaMiniaturas);
    }

    public ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_rutas.CarpetaRaiz, recursive: true);
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Validar_UnRespaldoBueno_NoDejaArchivosEnLaCarpetaTemporal()
    {
        string temporal = Path.Combine(_rutas.CarpetaRaiz, "temporal");
        Directory.CreateDirectory(temporal);
        var almacen = new AlmacenDeRespaldos(_rutas, _fabrica, _cambio, NullLogger<AlmacenDeRespaldos>.Instance, temporal);
        await almacen.CrearAsync(Zip, Cancelacion);

        (await almacen.ValidarAsync(Zip, Cancelacion)).EsExitoso.ShouldBeTrue();

        Directory.GetFileSystemEntries(temporal).ShouldBeEmpty();
    }

    [Fact]
    public async Task Validar_ArchivoQueNoEsRespaldo_LoRechaza()
    {
        string falso = Path.Combine(_rutas.CarpetaRaiz, "falso.zip");
        await File.WriteAllTextAsync(falso, "no soy un zip", Cancelacion);

        (await _almacen.ValidarAsync(falso, Cancelacion)).Error!.ShouldContain("no es un respaldo");
    }

    [Fact]
    public async Task Validar_ZipSinBase_LoRechaza()
    {
        string otro = Path.Combine(_rutas.CarpetaRaiz, "otro.zip");
        using (var zip = ZipFile.Open(otro, ZipArchiveMode.Create))
        {
            zip.CreateEntry("leeme.txt");
        }

        (await _almacen.ValidarAsync(otro, Cancelacion)).Error!.ShouldContain("no es un respaldo");
    }

    [Fact]
    public async Task Crear_ConLaBaseOcupadaUnMomento_EsperaSinDetenerAQuienLlama()
    {
        SqliteConnection.ClearAllPools();
        await using var otra = new SqliteConnection($"Data Source={_rutas.ArchivoBaseDeDatos};Pooling=False");
        await otra.OpenAsync(Cancelacion);
        await using var comando = otra.CreateCommand();
        comando.CommandText = "PRAGMA locking_mode = EXCLUSIVE; BEGIN IMMEDIATE; UPDATE MetodoPago SET Nombre = Nombre; COMMIT;";
        await comando.ExecuteNonQueryAsync(Cancelacion);

        var copia = _almacen.CrearAsync(Zip, Cancelacion);
        await Task.Delay(300, Cancelacion);
        copia.IsCompleted.ShouldBeFalse();
        await otra.CloseAsync();
        await copia;

        (await _almacen.ValidarAsync(Zip, Cancelacion)).EsExitoso.ShouldBeTrue();
    }

    [Fact]
    public async Task Validar_RespaldoDeUnaVersionMasNueva_PideActualizar()
    {
        await using (var contexto = _fabrica.CreateDbContext())
        {
            await contexto.Database.ExecuteSqlRawAsync(
                "INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES ('29991231000000_Futura', '10.0.0')",
                Cancelacion);
        }

        await _almacen.CrearAsync(Zip, Cancelacion);

        (await _almacen.ValidarAsync(Zip, Cancelacion)).Error!.ShouldContain("versión más nueva");
    }

    [Fact]
    public async Task Validar_RespaldoConLaBaseDanada_LoRechaza()
    {
        await _almacen.CrearAsync(Zip, Cancelacion);
        await DanarUnIndiceDelRespaldoAsync();

        (await _almacen.ValidarAsync(Zip, Cancelacion)).Error!.ShouldContain("dañado");
    }

    [Fact]
    public async Task Inicializar_ConCambiosPendientesEnLaBase_GuardaUnaCopiaAntesYLosAplica()
    {
        var rutas = new RutasDeDatos(Path.Combine(_rutas.CarpetaRaiz, "vieja"));
        Directory.CreateDirectory(rutas.CarpetaRaiz);
        var fabrica = new FabricaDeContextos(rutas.ArchivoBaseDeDatos, conUnaMigracionAnterior: true);
        await using (var contexto = fabrica.CreateDbContext())
        {
            await ConUnaMigracionAnterior.DejarSoloLaAnteriorAsync(contexto, Cancelacion);
        }

        var cambio = new CambioDeDatos(rutas, NullLogger<CambioDeDatos>.Instance);
        var almacen = new AlmacenDeRespaldos(rutas, fabrica, cambio, NullLogger<AlmacenDeRespaldos>.Instance);
        await new InicializadorBaseDeDatos(fabrica, rutas, cambio, almacen, TimeProvider.System).InicializarAsync(Cancelacion);

        Directory.GetFiles(rutas.CarpetaRespaldos, "respaldo-antes-de-actualizar-*.zip").Length.ShouldBe(1);
        await using var actualizada = fabrica.CreateDbContext();
        (await actualizada.Database.GetPendingMigrationsAsync(Cancelacion)).ShouldBeEmpty();
        (await actualizada.MetodosPago.CountAsync(Cancelacion)).ShouldBe(5);
    }

    [Fact]
    public async Task Crear_ConElNombreOcupado_NoPisaElRespaldoQueYaEsta()
    {
        await File.WriteAllTextAsync(Zip, "el de antes", Cancelacion);

        string segundo = await _almacen.CrearAsync(Zip, Cancelacion);
        string tercero = await _almacen.CrearAsync(Zip, Cancelacion);

        (Path.GetFileName(segundo), Path.GetFileName(tercero)).ShouldBe(("copia-2.zip", "copia-3.zip"));
        (await File.ReadAllTextAsync(Zip, Cancelacion)).ShouldBe("el de antes");
        (await _almacen.ValidarAsync(tercero, Cancelacion)).EsExitoso.ShouldBeTrue();
    }

    [Fact]
    public async Task Crear_ConLaBaseDanada_LoDiceSinHablarDelDisco()
    {
        SqliteConnection.ClearAllPools();
        foreach (string sufijo in (string[])["-wal", "-shm"])
        {
            File.Delete(_rutas.ArchivoBaseDeDatos + sufijo);
        }

        await File.WriteAllTextAsync(_rutas.ArchivoBaseDeDatos, new string('x', 8192), Cancelacion);

        await Should.ThrowAsync<InvalidDataException>(() => _almacen.CrearAsync(Zip, Cancelacion));
    }

    [Fact]
    public async Task Eliminar_UnRespaldoEnUso_NoFalla()
    {
        await _almacen.CrearAsync(Zip, Cancelacion);

        await using (new FileStream(Zip, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Should.NotThrow(() => _almacen.Eliminar(Zip));
        }

        File.Exists(Zip).ShouldBeTrue();
    }

    [Fact]
    public async Task Crear_ConUnTemporalDeUnIntentoCortado_LoReemplaza()
    {
        await File.WriteAllTextAsync(Zip + ".tmp", "a medias", Cancelacion);

        await _almacen.CrearAsync(Zip, Cancelacion);

        (await _almacen.ValidarAsync(Zip, Cancelacion)).EsExitoso.ShouldBeTrue();
        File.Exists(Zip + ".tmp").ShouldBeFalse();
    }

    [Fact]
    public async Task Crear_BorraSoloLosTemporalesOlvidadosDelPrograma()
    {
        string temporal = Path.Combine(_rutas.CarpetaRaiz, "temporal");
        Directory.CreateDirectory(temporal);
        Directory.CreateDirectory(_rutas.CarpetaRespaldos);
        string olvidada = await CrearTemporalAsync(temporal, "ivranoq-0123456789abcdef0123456789abcdef.db", dias: 2);
        string suWal = await CrearTemporalAsync(temporal, "ivranoq-0123456789abcdef0123456789abcdef.db-wal", dias: 2);
        string reciente = await CrearTemporalAsync(temporal, "ivranoq-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa.db", dias: 0);
        string enUso = await CrearTemporalAsync(temporal, "ivranoq-bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb.db", dias: 2);
        string ajena = await CrearTemporalAsync(temporal, "ivranoq-contabilidad.db", dias: 2);
        string zipCortado = await CrearTemporalAsync(_rutas.CarpetaRespaldos, "respaldo-automatico-2026-12-01.zip.tmp", dias: 0);
        string zipAjeno = await CrearTemporalAsync(_rutas.CarpetaRespaldos, "fotos.zip.tmp", dias: 2);
        var almacen = new AlmacenDeRespaldos(_rutas, _fabrica, _cambio, NullLogger<AlmacenDeRespaldos>.Instance, temporal);

        await using (new FileStream(enUso, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            await almacen.CrearAsync(Path.Combine(_rutas.CarpetaRespaldos, "respaldo-automatico-2026-12-02.zip"), Cancelacion);
        }

        Directory.GetFiles(temporal).ShouldBe([reciente, enUso, ajena], ignoreOrder: true);
        File.Exists(zipCortado).ShouldBeFalse();
        File.Exists(zipAjeno).ShouldBeTrue();
        (File.Exists(olvidada), File.Exists(suWal)).ShouldBe((false, false));
    }

    [Fact]
    public async Task Validar_SiNoSePuedeLeerElArchivo_NoDiceQueEstaDanado()
    {
        await _almacen.CrearAsync(Zip, Cancelacion);

        await using (new FileStream(Zip, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            await Should.ThrowAsync<IOException>(() => _almacen.ValidarAsync(Zip, Cancelacion));
        }
    }

    // Con un archivo que no es un zip, el error sale en el mismo hilo que estaba leyendo.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LeerUnRespaldo_NoOcupaElHiloDeQuienLlama(bool validar)
    {
        await File.WriteAllTextAsync(Zip, "no soy un zip", Cancelacion);
        var hilos = new System.Collections.Concurrent.ConcurrentBag<int>();
        int deQuienLlama = 0;
        void Anotar(object? origen, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e)
        {
            if (e.Exception is InvalidDataException)
            {
                hilos.Add(Environment.CurrentManagedThreadId);
            }
        }

        var hilo = new Thread(() =>
        {
            deQuienLlama = Environment.CurrentManagedThreadId;
            AppDomain.CurrentDomain.FirstChanceException += Anotar;
            Task lectura = validar ? _almacen.ValidarAsync(Zip, Cancelacion) : _almacen.RestaurarAsync(Zip, Cancelacion);
            ((IAsyncResult)lectura).AsyncWaitHandle.WaitOne();
            AppDomain.CurrentDomain.FirstChanceException -= Anotar;
        });
        hilo.Start();
        hilo.Join();

        hilos.ShouldNotBeEmpty();
        hilos.ShouldNotContain(deQuienLlama);
    }

    private static async Task<string> CrearTemporalAsync(string carpeta, string nombre, int dias)
    {
        string ruta = Path.Combine(carpeta, nombre);
        await File.WriteAllTextAsync(ruta, "datos", Cancelacion);
        File.SetCreationTimeUtc(ruta, DateTime.UtcNow.AddDays(-dias));
        return ruta;
    }

    // La tabla de migraciones queda bien: sin la revisión de integridad, el respaldo pasaría por bueno.
    private async Task DanarUnIndiceDelRespaldoAsync()
    {
        string baseExtraida = Path.Combine(_rutas.CarpetaRaiz, "extraida.db");
        using (var zip = ZipFile.Open(Zip, ZipArchiveMode.Update))
        {
            zip.GetEntry("ivranoq.db")!.ExtractToFile(baseExtraida);
        }

        long tamanoDePagina;
        long paginaDelIndice;
        await using (var conexion = new SqliteConnection($"Data Source={baseExtraida};Pooling=False"))
        {
            await conexion.OpenAsync(Cancelacion);
            await using var comando = conexion.CreateCommand();
            comando.CommandText = "PRAGMA page_size";
            tamanoDePagina = (long)(await comando.ExecuteScalarAsync(Cancelacion))!;
            comando.CommandText = "SELECT rootpage FROM sqlite_master WHERE type = 'index' AND sql IS NOT NULL " +
                "AND tbl_name <> '__EFMigrationsHistory' ORDER BY rootpage LIMIT 1";
            paginaDelIndice = (long)(await comando.ExecuteScalarAsync(Cancelacion))!;
        }

        await using (var archivo = new FileStream(baseExtraida, FileMode.Open, FileAccess.Write))
        {
            archivo.Seek((paginaDelIndice - 1) * tamanoDePagina, SeekOrigin.Begin);
            await archivo.WriteAsync(Enumerable.Repeat((byte)0x5A, (int)tamanoDePagina).ToArray(), Cancelacion);
        }

        using (var zip = ZipFile.Open(Zip, ZipArchiveMode.Update))
        {
            zip.GetEntry("ivranoq.db")!.Delete();
            zip.CreateEntryFromFile(baseExtraida, "ivranoq.db");
        }
    }

    private sealed class FabricaDeContextos(string archivo, bool conUnaMigracionAnterior = false)
        : IDbContextFactory<TreovenDbContext>
    {
        public TreovenDbContext CreateDbContext()
        {
            var opciones = new DbContextOptionsBuilder<TreovenDbContext>().UseSqlite(ConexionSqlite.CadenaPara(archivo));
            return new(conUnaMigracionAnterior ? ConUnaMigracionAnterior.En(opciones).Options : opciones.Options);
        }
    }
}
