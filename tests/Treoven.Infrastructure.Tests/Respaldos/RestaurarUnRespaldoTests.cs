using System.IO.Compression;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Treoven.Domain.Configuracion;
using Treoven.Infrastructure.Almacenamiento;
using Treoven.Infrastructure.Persistencia;
using Treoven.Infrastructure.Respaldos;

namespace Treoven.Infrastructure.Tests.Respaldos;

public sealed class RestaurarUnRespaldoTests : IAsyncLifetime
{
    private readonly RutasDeDatos _rutas =
        new(Path.Combine(Path.GetTempPath(), "Treoven.Pruebas", Guid.NewGuid().ToString("N")));

    private readonly RegistroEnMemoria _registro = new();

    private FabricaDeContextos _fabrica = null!;
    private AlmacenDeRespaldos _almacen = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    private string Zip => Path.Combine(_rutas.CarpetaRaiz, "copia.zip");

    public async ValueTask InitializeAsync()
    {
        _fabrica = new FabricaDeContextos(_rutas.ArchivoBaseDeDatos);
        var cambio = new CambioDeDatos(_rutas, NullLogger<CambioDeDatos>.Instance);
        _almacen = new AlmacenDeRespaldos(_rutas, _fabrica, cambio, _registro);
        await new InicializadorBaseDeDatos(_fabrica, _rutas, cambio, _almacen, TimeProvider.System).InicializarAsync(Cancelacion);
        Directory.CreateDirectory(_rutas.CarpetaMiniaturas);
    }

    public ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_rutas.CarpetaRaiz, recursive: true);
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Restaurar_LoAnotaConLaFechaDelRespaldo_YLosRegistrosSeConservan()
    {
        Directory.CreateDirectory(_rutas.CarpetaLogs);
        string registro = Path.Combine(_rutas.CarpetaLogs, "treoven-20261225.log");
        await File.WriteAllTextAsync(registro, "Iniciado", Cancelacion);
        await _almacen.CrearAsync(Zip, Cancelacion);
        using (var zip = ZipFile.Open(Zip, ZipArchiveMode.Update))
        {
            zip.GetEntry("treoven.db")!.LastWriteTime = new DateTime(2026, 12, 10, 8, 30, 0);
        }

        await _almacen.RestaurarAsync(Zip, Cancelacion);

        _registro.Mensajes.ShouldBe(["Restaurando el respaldo del 2026-12-10 08:30", "Respaldo restaurado"]);
        (await File.ReadAllTextAsync(registro, Cancelacion)).ShouldBe("Iniciado");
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
    public async Task Restaurar_BorraLosRecibosViejos()
    {
        await _almacen.CrearAsync(Zip, Cancelacion);
        string recibo = await GuardarReciboAsync("Recibo 1.pdf");

        await _almacen.RestaurarAsync(Zip, Cancelacion);

        File.Exists(recibo).ShouldBeFalse();
    }

    [Fact]
    public async Task Restaurar_ConUnReciboAbierto_TerminaBien()
    {
        await _almacen.CrearAsync(Zip, Cancelacion);
        await AgregarMetodoAsync("Vale");
        string abierto = await GuardarReciboAsync("Recibo 1.pdf");
        string cerrado = await GuardarReciboAsync("Recibo 2.pdf");

        await using (new FileStream(abierto, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            await _almacen.RestaurarAsync(Zip, Cancelacion);
        }

        await using var contexto = _fabrica.CreateDbContext();
        (await contexto.MetodosPago.AnyAsync(m => m.Nombre == "Vale", Cancelacion)).ShouldBeFalse();
        File.Exists(abierto).ShouldBeTrue();
        File.Exists(cerrado).ShouldBeFalse();
    }

    [Fact]
    public async Task Restaurar_ConUnaBaseQueNoSirve_DiceQueEstaDanadaYConservaLosRecibos()
    {
        using (var zip = ZipFile.Open(Zip, ZipArchiveMode.Create))
        {
            await using var entrada = zip.CreateEntry("treoven.db").Open();
            await entrada.WriteAsync("no soy una base"u8.ToArray(), Cancelacion);
        }

        string recibo = await GuardarReciboAsync("Recibo 1.pdf");

        await Should.ThrowAsync<InvalidDataException>(() => _almacen.RestaurarAsync(Zip, Cancelacion));

        File.Exists(recibo).ShouldBeTrue();
    }

    // La base es buena: solo lo detiene la revisión de cada ruta.
    [Fact]
    public async Task Restaurar_UnZipQueQuiereEscribirFuera_NoTocaNada()
    {
        string intruso = Guid.NewGuid().ToString("N") + ".txt";
        await File.WriteAllTextAsync(Foto("a.jpg"), "foto a", Cancelacion);
        await _almacen.CrearAsync(Zip, Cancelacion);
        using (var zip = ZipFile.Open(Zip, ZipArchiveMode.Update))
        {
            await using var entrada = zip.CreateEntry($"imagenes/../../{intruso}").Open();
            await entrada.WriteAsync("intruso"u8.ToArray(), Cancelacion);
        }

        await AgregarMetodoAsync("Vale");
        await File.WriteAllTextAsync(Foto("b.jpg"), "foto b", Cancelacion);

        await Should.ThrowAsync<InvalidDataException>(() => _almacen.RestaurarAsync(Zip, Cancelacion));

        File.Exists(Path.Combine(Path.GetDirectoryName(_rutas.CarpetaRaiz)!, intruso)).ShouldBeFalse();
        await using var contexto = _fabrica.CreateDbContext();
        (await contexto.MetodosPago.AnyAsync(m => m.Nombre == "Vale", Cancelacion)).ShouldBeTrue();
        File.Exists(Foto("b.jpg")).ShouldBeTrue();
        CarpetasDeImagenes().ShouldBe(["imagenes"]);
    }

    [Fact]
    public async Task Restaurar_SiLaCopiaDeLaBaseFalla_DevuelveLasFotos()
    {
        await File.WriteAllTextAsync(Foto("a.jpg"), "foto a", Cancelacion);
        await CrearRespaldoQueNoSePuedeCopiarAsync();

        await Should.ThrowAsync<IOException>(() => _almacen.RestaurarAsync(Zip, Cancelacion));

        (await File.ReadAllTextAsync(Foto("a.jpg"), Cancelacion)).ShouldBe("foto a");
        File.Exists(Foto("nueva.jpg")).ShouldBeFalse();
        CarpetasDeImagenes().ShouldBe(["imagenes"]);
    }

    private IEnumerable<string> CarpetasDeImagenes() =>
        Directory.GetDirectories(_rutas.CarpetaRaiz, "imagenes*").Select(c => Path.GetFileName(c)!);

    // SQLite no copia sobre una base en modo WAL si el tamaño de página es otro: falla cuando las fotos ya se cambiaron.
    private async Task CrearRespaldoQueNoSePuedeCopiarAsync()
    {
        string otra = Path.Combine(_rutas.CarpetaRaiz, "otra.db");
        await using (var conexion = new SqliteConnection($"Data Source={otra};Pooling=False"))
        {
            await conexion.OpenAsync(Cancelacion);
            await using var comando = conexion.CreateCommand();
            comando.CommandText = "PRAGMA page_size = 1024; CREATE TABLE Algo (Id INTEGER);";
            await comando.ExecuteNonQueryAsync(Cancelacion);
        }

        using var zip = ZipFile.Open(Zip, ZipArchiveMode.Create);
        zip.CreateEntryFromFile(otra, "treoven.db");
        await using var foto = zip.CreateEntry("imagenes/productos/nueva.jpg").Open();
        await foto.WriteAsync("foto nueva"u8.ToArray(), Cancelacion);
    }

    private string Foto(string nombre) => Path.Combine(_rutas.CarpetaImagenesProductos, nombre);

    private async Task<string> GuardarReciboAsync(string nombre)
    {
        Directory.CreateDirectory(_rutas.CarpetaRecibos);
        string ruta = Path.Combine(_rutas.CarpetaRecibos, nombre);
        await File.WriteAllTextAsync(ruta, "recibo", Cancelacion);
        return ruta;
    }

    private async Task AgregarMetodoAsync(string nombre)
    {
        await using var contexto = _fabrica.CreateDbContext();
        contexto.MetodosPago.Add(new MetodoPago(nombre, 9, esEfectivo: false));
        await contexto.SaveChangesAsync(Cancelacion);
    }

    private sealed class FabricaDeContextos(string archivo) : IDbContextFactory<TreovenDbContext>
    {
        public TreovenDbContext CreateDbContext() => new(new DbContextOptionsBuilder<TreovenDbContext>()
            .UseSqlite(ConexionSqlite.CadenaPara(archivo)).Options);
    }

    private sealed class RegistroEnMemoria : ILogger<AlmacenDeRespaldos>
    {
        public List<string> Mensajes { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Mensajes.Add(formatter(state, exception));
    }
}
