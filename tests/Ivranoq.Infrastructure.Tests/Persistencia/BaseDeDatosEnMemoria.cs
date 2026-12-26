using Ivranoq.Domain.Configuracion;
using Ivranoq.Infrastructure.Persistencia;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Ivranoq.Infrastructure.Tests.Persistencia;

// SQLite real en memoria: el proveedor InMemory de EF Core no respeta índices únicos ni claves foráneas.
internal sealed class BaseDeDatosEnMemoria : IAsyncDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly DbContextOptions<IvranoqDbContext> _opciones;

    private BaseDeDatosEnMemoria(SqliteConnection conexion)
    {
        _conexion = conexion;
        _opciones = new DbContextOptionsBuilder<IvranoqDbContext>().UseSqlite(conexion).LogTo(
            Consultas.Add, (evento, _) => evento == RelationalEventId.CommandExecuted).Options;
    }

    public List<string> Consultas { get; } = [];

    public static async Task<BaseDeDatosEnMemoria> CrearAsync()
    {
        var conexion = new SqliteConnection(ConexionSqlite.CadenaPara(":memory:"));
        await conexion.OpenAsync(TestContext.Current.CancellationToken);

        var baseDeDatos = new BaseDeDatosEnMemoria(conexion);
        await using var contexto = baseDeDatos.NuevoContexto();
        await contexto.Database.MigrateAsync(TestContext.Current.CancellationToken);

        return baseDeDatos;
    }

    public IvranoqDbContext NuevoContexto() => new(_opciones);

    public async Task<Guid> CrearCategoriaAsync(string nombre)
    {
        await using var contexto = NuevoContexto();
        var categoria = new Categoria(nombre, await contexto.Categorias.CountAsync(TestContext.Current.CancellationToken) + 1);
        contexto.Categorias.Add(categoria);
        await contexto.SaveChangesAsync(TestContext.Current.CancellationToken);
        return categoria.Id;
    }

    public IDbContextFactory<IvranoqDbContext> ComoFabrica() => new Fabrica(this);

    public ValueTask DisposeAsync() => _conexion.DisposeAsync();

    private sealed class Fabrica(BaseDeDatosEnMemoria baseDeDatos) : IDbContextFactory<IvranoqDbContext>
    {
        public IvranoqDbContext CreateDbContext() => baseDeDatos.NuevoContexto();
    }
}
