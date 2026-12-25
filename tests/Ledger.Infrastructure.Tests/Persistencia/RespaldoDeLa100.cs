using Ledger.Domain.Common;
using Ledger.Infrastructure.Almacenamiento;
using Ledger.Infrastructure.Persistencia;
using Ledger.Infrastructure.Respaldos;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ledger.Infrastructure.Tests.Persistencia;

// El respaldo lo hizo el programa 1.0.0 con datos inventados. No se vuelve a hacer: es lo que ya tienen los negocios.
public sealed class RespaldoDeLa100 : IAsyncLifetime
{
    private static readonly string Archivo = Path.Combine(AppContext.BaseDirectory, "Datos", "respaldo-1.0.0.zip");

    public RutasDeDatos Rutas { get; } =
        new(Path.Combine(Path.GetTempPath(), "Ledger.Pruebas", Guid.NewGuid().ToString("N")));

    public Resultado Validacion { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        var fabrica = new FabricaDeContextos(Rutas.ArchivoBaseDeDatos);
        var cambio = new CambioDeDatos(Rutas, NullLogger<CambioDeDatos>.Instance);
        var almacen = new AlmacenDeRespaldos(Rutas, fabrica, cambio, NullLogger<AlmacenDeRespaldos>.Instance);
        var inicializador = new InicializadorBaseDeDatos(fabrica, Rutas, cambio, almacen, TimeProvider.System);

        await inicializador.InicializarAsync();
        Validacion = await almacen.ValidarAsync(Archivo, CancellationToken.None);
        await almacen.RestaurarAsync(Archivo, CancellationToken.None);
        await inicializador.InicializarAsync();
    }

    public LedgerDbContext Abrir() => new FabricaDeContextos(Rutas.ArchivoBaseDeDatos).CreateDbContext();

    public ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(Rutas.CarpetaRaiz, recursive: true);
        return ValueTask.CompletedTask;
    }

    private sealed class FabricaDeContextos(string archivo) : IDbContextFactory<LedgerDbContext>
    {
        public LedgerDbContext CreateDbContext() => new(new DbContextOptionsBuilder<LedgerDbContext>()
            .UseSqlite(ConexionSqlite.CadenaPara(archivo)).Options);
    }
}
