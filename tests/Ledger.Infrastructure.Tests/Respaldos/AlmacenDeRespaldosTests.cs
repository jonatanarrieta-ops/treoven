using System.IO.Compression;
using Ledger.Domain.Configuracion;
using Ledger.Infrastructure.Almacenamiento;
using Ledger.Infrastructure.Persistencia;
using Ledger.Infrastructure.Respaldos;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Ledger.Infrastructure.Tests.Respaldos;

public sealed class AlmacenDeRespaldosTests : IAsyncLifetime
{
    private readonly RutasDeDatos _rutas =
        new(Path.Combine(Path.GetTempPath(), "Ledger.Pruebas", Guid.NewGuid().ToString("N")));

    private FabricaDeContextos _fabrica = null!;
    private AlmacenDeRespaldos _almacen = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    private string Zip => Path.Combine(_rutas.CarpetaRaiz, "copia.zip");

    public async ValueTask InitializeAsync()
    {
        _fabrica = new FabricaDeContextos(_rutas.ArchivoBaseDeDatos);
        await new InicializadorBaseDeDatos(_fabrica, _rutas).InicializarAsync(Cancelacion);
        _almacen = new AlmacenDeRespaldos(_rutas, _fabrica);
        Directory.CreateDirectory(_rutas.CarpetaMiniaturas);
    }

    public ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_rutas.CarpetaRaiz, recursive: true);
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task CrearYRestaurar_DevuelveLaBaseYLasFotosComoEstaban()
    {
        await AgregarMetodoAsync("Bono regalo");
        await File.WriteAllTextAsync(Foto("a.jpg"), "foto a", Cancelacion);
        await File.WriteAllTextAsync(Path.Combine(_rutas.CarpetaMiniaturas, "a.jpg"), "mini a", Cancelacion);

        await _almacen.CrearAsync(Zip, Cancelacion);

        await AgregarMetodoAsync("Vale");
        File.Delete(Foto("a.jpg"));
        await File.WriteAllTextAsync(Foto("b.jpg"), "foto b", Cancelacion);

        (await _almacen.ValidarAsync(Zip, Cancelacion)).EsExitoso.ShouldBeTrue();
        await _almacen.RestaurarAsync(Zip, Cancelacion);

        await using var contexto = _fabrica.CreateDbContext();
        (await contexto.MetodosPago.Select(m => m.Nombre).ToListAsync(Cancelacion)).ShouldBe(
            ["Efectivo", "Nequi", "Daviplata", "Transferencia", "Tarjeta", "Bono regalo"], ignoreOrder: true);
        (await File.ReadAllTextAsync(Foto("a.jpg"), Cancelacion)).ShouldBe("foto a");
        File.Exists(Path.Combine(_rutas.CarpetaMiniaturas, "a.jpg")).ShouldBeTrue();
        File.Exists(Foto("b.jpg")).ShouldBeFalse();
    }

    [Fact]
    public async Task Validar_UnRespaldoBueno_NoDejaArchivosEnLaCarpetaTemporal()
    {
        string temporal = Path.Combine(_rutas.CarpetaRaiz, "temporal");
        Directory.CreateDirectory(temporal);
        var almacen = new AlmacenDeRespaldos(_rutas, _fabrica, temporal);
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
    public async Task Crear_ConLaBaseOcupadaUnMomento_EsperaYLaCopia()
    {
        SqliteConnection.ClearAllPools();
        await using var otra = new SqliteConnection($"Data Source={_rutas.ArchivoBaseDeDatos};Pooling=False");
        await otra.OpenAsync(Cancelacion);
        await using var comando = otra.CreateCommand();
        comando.CommandText = "PRAGMA locking_mode = EXCLUSIVE; BEGIN IMMEDIATE; UPDATE MetodoPago SET Nombre = Nombre; COMMIT;";
        await comando.ExecuteNonQueryAsync(Cancelacion);

        var copia = Task.Run(() => _almacen.CrearAsync(Zip, Cancelacion), Cancelacion);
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
    public async Task Inicializar_ConCambiosPendientesEnLaBase_GuardaUnaCopiaAntes()
    {
        var rutas = new RutasDeDatos(Path.Combine(_rutas.CarpetaRaiz, "vieja"));
        Directory.CreateDirectory(rutas.CarpetaRaiz);
        var fabrica = new FabricaDeContextos(rutas.ArchivoBaseDeDatos);
        await using (var contexto = fabrica.CreateDbContext())
        {
            // Con una sola migración no hay una base vieja de verdad: se simula una que ya aplicó otra migración.
            var historial = contexto.GetService<IHistoryRepository>();
            await contexto.Database.ExecuteSqlRawAsync(historial.GetCreateScript(), Cancelacion);
            await contexto.Database.ExecuteSqlRawAsync(
                historial.GetInsertScript(new HistoryRow("20000101000000_Anterior", "10.0.0")), Cancelacion);
        }

        var almacen = new AlmacenDeRespaldos(rutas, fabrica);
        await new InicializadorBaseDeDatos(fabrica, rutas, almacen).InicializarAsync(Cancelacion);

        Directory.GetFiles(rutas.CarpetaRespaldos, "respaldo-antes-de-actualizar-*.zip").Length.ShouldBe(1);
    }

    private string Foto(string nombre) => Path.Combine(_rutas.CarpetaImagenesProductos, nombre);

    private async Task AgregarMetodoAsync(string nombre)
    {
        await using var contexto = _fabrica.CreateDbContext();
        contexto.MetodosPago.Add(new MetodoPago(nombre, 9, esEfectivo: false));
        await contexto.SaveChangesAsync(Cancelacion);
    }

    // La tabla de migraciones queda bien: sin la revisión de integridad, el respaldo pasaría por bueno.
    private async Task DanarUnIndiceDelRespaldoAsync()
    {
        string baseExtraida = Path.Combine(_rutas.CarpetaRaiz, "extraida.db");
        using (var zip = ZipFile.Open(Zip, ZipArchiveMode.Update))
        {
            zip.GetEntry("ledger.db")!.ExtractToFile(baseExtraida);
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
            zip.GetEntry("ledger.db")!.Delete();
            zip.CreateEntryFromFile(baseExtraida, "ledger.db");
        }
    }

    private sealed class FabricaDeContextos(string archivo) : IDbContextFactory<LedgerDbContext>
    {
        public LedgerDbContext CreateDbContext() =>
            new(new DbContextOptionsBuilder<LedgerDbContext>().UseSqlite(ConexionSqlite.CadenaPara(archivo)).Options);
    }
}
