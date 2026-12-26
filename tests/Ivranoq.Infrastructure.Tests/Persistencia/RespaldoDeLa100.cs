using Ivranoq.Domain.Common;
using Ivranoq.Infrastructure.Almacenamiento;
using Ivranoq.Infrastructure.Persistencia;
using Ivranoq.Infrastructure.Respaldos;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ivranoq.Infrastructure.Tests.Persistencia;

// El respaldo lo hizo el programa 1.0.0 con datos inventados. No se vuelve a hacer: es lo que ya tienen los negocios.
public sealed class RespaldoDeLa100 : IAsyncLifetime
{
    private static readonly string Archivo = Path.Combine(AppContext.BaseDirectory, "Datos", "respaldo-1.0.0.zip");

    public RutasDeDatos Rutas { get; } =
        new(Path.Combine(Path.GetTempPath(), "Ivranoq.Pruebas", Guid.NewGuid().ToString("N")));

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

    public IvranoqDbContext Abrir() => new FabricaDeContextos(Rutas.ArchivoBaseDeDatos).CreateDbContext();

    public ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(Rutas.CarpetaRaiz, recursive: true);
        return ValueTask.CompletedTask;
    }

    private sealed class FabricaDeContextos(string archivo) : IDbContextFactory<IvranoqDbContext>
    {
        public IvranoqDbContext CreateDbContext() => new(new DbContextOptionsBuilder<IvranoqDbContext>()
            .UseSqlite(ConexionSqlite.CadenaPara(archivo)).Options);
    }
}
