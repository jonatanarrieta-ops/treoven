using Ledger.Domain.Common;
using Ledger.Domain.Ventas;
using Ledger.Infrastructure.Almacenamiento;
using Ledger.Infrastructure.Persistencia;
using Ledger.Infrastructure.Respaldos;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ledger.Infrastructure.Tests.Persistencia;

// El respaldo lo hizo el programa 1.0.0 con datos inventados. No se vuelve a hacer: es lo que ya tienen los negocios.
public sealed class CompatibilidadTests : IAsyncLifetime
{
    private static readonly string Respaldo = Path.Combine(AppContext.BaseDirectory, "Datos", "respaldo-1.0.0.zip");

    private readonly RutasDeDatos _rutas =
        new(Path.Combine(Path.GetTempPath(), "Ledger.Pruebas", Guid.NewGuid().ToString("N")));

    private FabricaDeContextos _fabrica = null!;
    private CambioDeDatos _cambio = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _fabrica = new FabricaDeContextos(_rutas.ArchivoBaseDeDatos);
        _cambio = new CambioDeDatos(_rutas, NullLogger<CambioDeDatos>.Instance);
        await AbrirAsync();
    }

    public ValueTask DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_rutas.CarpetaRaiz, recursive: true);
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task UnRespaldoDeLa100_SeRestauraCompleto()
    {
        var almacen = new AlmacenDeRespaldos(_rutas, _fabrica, _cambio, NullLogger<AlmacenDeRespaldos>.Instance);
        (await almacen.ValidarAsync(Respaldo, Cancelacion)).EsExitoso.ShouldBeTrue();
        await almacen.RestaurarAsync(Respaldo, Cancelacion);
        await AbrirAsync();

        await using var contexto = _fabrica.CreateDbContext();
        (await contexto.Database.GetPendingMigrationsAsync(Cancelacion)).ShouldBeEmpty();

        var ventas = await contexto.Ventas.Include(v => v.Lineas).Include(v => v.Pagos).OrderBy(v => v.Numero).ToListAsync(Cancelacion);
        ventas.Select(v => (v.Numero, v.Condicion, v.TotalBruto, v.Saldo, v.Anulada)).ShouldBe(
        [
            (1, CondicionDePago.Contado, Money.De(90_000m), Money.Cero, false),
            (2, CondicionDePago.Credito, Money.De(105_000m), Money.De(50_000m), false),
            (3, CondicionDePago.Contado, Money.De(20_000m), Money.Cero, true),
        ]);
        ventas[1].Pagos.Select(p => p.Monto).ShouldBe([Money.De(25_000m), Money.De(30_000m)], ignoreOrder: true);

        var productos = await contexto.Productos.Include(p => p.Presentaciones).OrderBy(p => p.Nombre).ToListAsync(Cancelacion);
        productos.Select(p => (p.Nombre, p.StockActual)).ShouldBe([("Camiseta azul", 11), ("Gorra negra", 4)]);
        (await contexto.Compras.CountAsync(Cancelacion)).ShouldBe(1);
        (await contexto.Gastos.SingleAsync(Cancelacion)).Valor.ShouldBe(Money.De(15_000m));

        var caja = await contexto.CajasDiarias.SingleAsync(Cancelacion);
        caja.EstaCerrada.ShouldBeTrue();
        caja.Contado.ShouldBe(Money.De(154_000m));
        caja.Cierre!.Esperado.ShouldBe(Money.De(155_000m));

        string foto = productos[0].ImagenId.ShouldNotBeNull();
        File.Exists(Path.Combine(_rutas.CarpetaImagenesProductos, $"{foto}.jpg")).ShouldBeTrue();
        File.Exists(Path.Combine(_rutas.CarpetaMiniaturas, $"{foto}.jpg")).ShouldBeTrue();
        Directory.GetFiles(_rutas.CarpetaMarca).ShouldHaveSingleItem();
    }

    private Task AbrirAsync() => new InicializadorBaseDeDatos(_fabrica, _rutas, _cambio).InicializarAsync(Cancelacion);

    private sealed class FabricaDeContextos(string archivo) : IDbContextFactory<LedgerDbContext>
    {
        public LedgerDbContext CreateDbContext() => new(new DbContextOptionsBuilder<LedgerDbContext>()
            .UseSqlite(ConexionSqlite.CadenaPara(archivo)).Options);
    }
}
