using Ledger.Infrastructure.Almacenamiento;
using Ledger.Infrastructure.Persistencia;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Tests.Persistencia;

public sealed class InicializadorBaseDeDatosTests : IDisposable
{
    private readonly RutasDeDatos _rutas =
        new(Path.Combine(Path.GetTempPath(), "Ledger.Pruebas", Guid.NewGuid().ToString("N")));

    [Fact]
    public async Task Inicializar_CreaLaCarpetaYLaBaseEnModoWal()
    {
        var fabrica = new FabricaDeContextos(_rutas.ArchivoBaseDeDatos);
        var inicializador = new InicializadorBaseDeDatos(fabrica, _rutas);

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
        var inicializador = new InicializadorBaseDeDatos(fabrica, _rutas);

        await inicializador.InicializarAsync(TestContext.Current.CancellationToken);
        await inicializador.InicializarAsync(TestContext.Current.CancellationToken);

        await using var contexto = fabrica.CreateDbContext();
        (await contexto.MetodosPago.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(5);
    }

    public void Dispose()
    {
        // SQLite mantiene conexiones en caché que bloquean el archivo; se liberan antes de borrar.
        SqliteConnection.ClearAllPools();
        Directory.Delete(_rutas.CarpetaRaiz, recursive: true);
    }

    private sealed class FabricaDeContextos(string archivo) : IDbContextFactory<LedgerDbContext>
    {
        public LedgerDbContext CreateDbContext() =>
            new(new DbContextOptionsBuilder<LedgerDbContext>().UseSqlite(ConexionSqlite.CadenaPara(archivo)).Options);
    }
}
