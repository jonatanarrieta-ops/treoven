using Treoven.Domain.Ventas;
using Treoven.Infrastructure.Almacenamiento;
using Treoven.Infrastructure.Persistencia;
using Treoven.Infrastructure.Respaldos;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Treoven.Infrastructure.Tests.Persistencia;

public sealed class InicializadorBaseDeDatosTests : IDisposable
{
    private readonly RutasDeDatos _rutas =
        new(Path.Combine(Path.GetTempPath(), "Ivranoq.Pruebas", Guid.NewGuid().ToString("N")));

    [Fact]
    public async Task Inicializar_CreaLaCarpetaYLaBaseEnModoWal()
    {
        var fabrica = new FabricaDeContextos(_rutas.ArchivoBaseDeDatos);
        var inicializador = Inicializador(fabrica);

        await inicializador.InicializarAsync(TestContext.Current.CancellationToken);

        File.Exists(_rutas.ArchivoBaseDeDatos).ShouldBeTrue();
        await using var conexion = new SqliteConnection(ConexionSqlite.CadenaPara(_rutas.ArchivoBaseDeDatos));
        await conexion.OpenAsync(TestContext.Current.CancellationToken);
        await using var comando = conexion.CreateCommand();
        comando.CommandText = "PRAGMA journal_mode;";
        (await comando.ExecuteScalarAsync(TestContext.Current.CancellationToken)).ShouldBe("wal");
    }

    [Fact]
    public async Task Inicializar_DosVeces_NoFallaNiDuplicaDatos()
    {
        var fabrica = new FabricaDeContextos(_rutas.ArchivoBaseDeDatos);
        var inicializador = Inicializador(fabrica);

        await inicializador.InicializarAsync(TestContext.Current.CancellationToken);
        await inicializador.InicializarAsync(TestContext.Current.CancellationToken);

        await using var contexto = fabrica.CreateDbContext();
        (await contexto.MetodosPago.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(5);
    }

    // Al migrar, EF Core deja creada la tabla con la que avisa que está migrando.
    [Fact]
    public async Task Inicializar_ConLaBaseAlDia_NoVuelveAMigrar()
    {
        var fabrica = new FabricaDeContextos(_rutas.ArchivoBaseDeDatos);
        var inicializador = Inicializador(fabrica);

        await inicializador.InicializarAsync(TestContext.Current.CancellationToken);
        (await TablasDeMigracionAsync(fabrica)).ShouldBe(1);

        await inicializador.InicializarAsync(TestContext.Current.CancellationToken);
        (await TablasDeMigracionAsync(fabrica)).ShouldBe(0);
    }

    [Fact]
    public async Task Inicializar_SiElArranqueAnteriorSeCorto_NoSeQuedaEsperando()
    {
        var fabrica = new FabricaDeContextos(_rutas.ArchivoBaseDeDatos, conUnaMigracionAnterior: true);
        Directory.CreateDirectory(_rutas.CarpetaRaiz);
        await using (var vieja = fabrica.CreateDbContext())
        {
            await ConUnaMigracionAnterior.DejarSoloLaAnteriorAsync(vieja, TestContext.Current.CancellationToken);
        }

        await EjecutarAsync(
            "CREATE TABLE __EFMigrationsLock (Id INTEGER NOT NULL PRIMARY KEY, Timestamp TEXT NOT NULL); " +
            "INSERT INTO __EFMigrationsLock (Id, Timestamp) VALUES (1, '2026-12-24 08:00:00')");

        using var limite = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limite.CancelAfter(TimeSpan.FromSeconds(10));
        await Inicializador(fabrica).InicializarAsync(limite.Token);

        await using var contexto = fabrica.CreateDbContext();
        (await contexto.MetodosPago.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(5);
    }

    [Fact]
    public async Task Inicializar_ConUnaBaseDeUnaVersionMasNueva_NoLaAbreNiLaToca()
    {
        var fabrica = new FabricaDeContextos(_rutas.ArchivoBaseDeDatos);
        var inicializador = Inicializador(fabrica);
        await inicializador.InicializarAsync(TestContext.Current.CancellationToken);
        await EjecutarAsync(
            "DELETE FROM __EFMigrationsHistory; " +
            "INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES ('29991231000000_Futura', '10.0.0')");
        byte[] antes = await File.ReadAllBytesAsync(_rutas.ArchivoBaseDeDatos, TestContext.Current.CancellationToken);

        var error = await Should.ThrowAsync<DatosQueNoSeAbrenException>(
            () => inicializador.InicializarAsync(TestContext.Current.CancellationToken));

        error.Message.ShouldBe("Estos datos son de una versión más nueva de Ivranoq. Instale la versión más reciente.");
        SqliteConnection.ClearAllPools();
        (await File.ReadAllBytesAsync(_rutas.ArchivoBaseDeDatos, TestContext.Current.CancellationToken)).ShouldBe(antes);
        Directory.Exists(_rutas.CarpetaRespaldos).ShouldBeFalse();
    }

    // El respaldo del día puede coincidir con un cobro.
    [Fact]
    public async Task MientrasElRespaldoLeeLaBase_SePuedeGuardarSinEsperar()
    {
        var cancelacion = TestContext.Current.CancellationToken;
        var fabrica = new FabricaDeContextos(_rutas.ArchivoBaseDeDatos);
        await Inicializador(fabrica).InicializarAsync(cancelacion);
        await using var lector = new SqliteConnection(ConexionSqlite.CadenaPara(_rutas.ArchivoBaseDeDatos));
        await lector.OpenAsync(cancelacion);
        await using var lectura = lector.BeginTransaction(deferred: true);
        await using var comando = lector.CreateCommand();
        comando.CommandText = "SELECT COUNT(*) FROM MetodoPago";
        await comando.ExecuteScalarAsync(cancelacion);

        await using var contexto = fabrica.CreateDbContext();
        contexto.Database.SetCommandTimeout(1);
        contexto.Clientes.Add(Cliente.Crear("Ana", null, DateTime.Now).Valor);

        (await contexto.SaveChangesAsync(cancelacion)).ShouldBe(1);
    }

    // Con una carpeta en el lugar de la base, SQLite no la puede abrir, igual que sin permisos.
    [Fact]
    public async Task Inicializar_SiElDiscoNoDeja_LoDistingueDeUnaBaseDanada()
    {
        Directory.CreateDirectory(_rutas.ArchivoBaseDeDatos);
        var inicializador = Inicializador(new FabricaDeContextos(_rutas.ArchivoBaseDeDatos));

        await Should.ThrowAsync<IOException>(() => inicializador.InicializarAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Inicializar_ConLaBaseDanada_NoLoCuentaComoProblemaDelDisco()
    {
        Directory.CreateDirectory(_rutas.CarpetaRaiz);
        await File.WriteAllTextAsync(
            _rutas.ArchivoBaseDeDatos, new string('x', 8192), TestContext.Current.CancellationToken);
        var inicializador = Inicializador(new FabricaDeContextos(_rutas.ArchivoBaseDeDatos));

        await Should.ThrowAsync<SqliteException>(() => inicializador.InicializarAsync(TestContext.Current.CancellationToken));
    }

    public void Dispose()
    {
        // SQLite mantiene conexiones en caché que bloquean el archivo; se liberan antes de borrar.
        SqliteConnection.ClearAllPools();
        Directory.Delete(_rutas.CarpetaRaiz, recursive: true);
    }

    private InicializadorBaseDeDatos Inicializador(IDbContextFactory<TreovenDbContext> fabrica)
    {
        var cambio = new CambioDeDatos(_rutas, NullLogger<CambioDeDatos>.Instance);
        var respaldos = new AlmacenDeRespaldos(_rutas, fabrica, cambio, NullLogger<AlmacenDeRespaldos>.Instance);
        return new InicializadorBaseDeDatos(fabrica, _rutas, cambio, respaldos, TimeProvider.System);
    }

    private static async Task<int> TablasDeMigracionAsync(FabricaDeContextos fabrica)
    {
        await using var contexto = fabrica.CreateDbContext();
        return await contexto.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS Value FROM sqlite_master WHERE name = '__EFMigrationsLock'")
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    private async Task EjecutarAsync(string sql)
    {
        SqliteConnection.ClearAllPools();
        await using var conexion = new SqliteConnection($"Data Source={_rutas.ArchivoBaseDeDatos};Pooling=False");
        await conexion.OpenAsync(TestContext.Current.CancellationToken);
        await using var comando = conexion.CreateCommand();
        comando.CommandText = sql;
        await comando.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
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
