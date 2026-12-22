using Ledger.Domain.Configuracion;
using Ledger.Infrastructure.Persistencia.Configuraciones;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Tests.Persistencia;

public sealed class MigracionesTests
{
    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Modelo_NoTieneCambiosSinMigracion()
    {
        // Si alguien cambia una entidad y olvida crear la migración, esta prueba falla.
        await using var baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        await using var contexto = baseDeDatos.NuevoContexto();

        contexto.Database.HasPendingModelChanges().ShouldBeFalse();
    }

    [Fact]
    public async Task BaseNueva_SeCreaDesdeCeroYQuedaAlDiaConInicial()
    {
        await using var baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        await using var contexto = baseDeDatos.NuevoContexto();

        var aplicadas = await contexto.Database.GetAppliedMigrationsAsync(Cancelacion);

        aplicadas.ShouldHaveSingleItem().ShouldEndWith("_Inicial");
        (await contexto.Database.GetPendingMigrationsAsync(Cancelacion)).ShouldBeEmpty();
    }

    [Fact]
    public async Task NombreDeCatalogo_EsUnicoSinDistinguirMayusculas()
    {
        await using var baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        await using var contexto = baseDeDatos.NuevoContexto();

        contexto.MetodosPago.Add(new MetodoPago("NEQUI", 6, esEfectivo: false));

        await Should.ThrowAsync<DbUpdateException>(() => contexto.SaveChangesAsync(Cancelacion));
    }

    [Fact]
    public async Task MovimientoConCompraInexistente_LoRechazaLaBaseDeDatos()
    {
        await using var baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        await using var contexto = baseDeDatos.NuevoContexto();
        var producto = Guid.CreateVersion7();
        var presentacion = Guid.CreateVersion7();
        await contexto.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO Producto (Id, Nombre, NombreBusqueda, PrecioVentaCentavos, Activo, FechaCreacion, FechaModificacion)
            VALUES ({producto}, 'Libreta', 'libreta', 0, 1, '2026-12-03', '2026-12-03');
            INSERT INTO Presentacion (Id, ProductoId, StockActual, CostoCentavos)
            VALUES ({presentacion}, {producto}, 0, 0);
            """,
            Cancelacion);

        await Should.ThrowAsync<Microsoft.Data.Sqlite.SqliteException>(() => contexto.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO MovimientoInventario (Id, PresentacionId, Tipo, Cantidad, CostoUnitarioCentavos, StockResultante,
                                              CostoPromedioResultanteCentavos, Fecha, CompraId)
            VALUES ({Guid.CreateVersion7()}, {presentacion}, 2, 1, 0, 1, 0, '2026-12-03', {Guid.CreateVersion7()})
            """,
            Cancelacion));
    }

    [Fact]
    public async Task MovimientoConVentaInexistente_LoRechazaLaBaseDeDatos()
    {
        await using var baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        await using var contexto = baseDeDatos.NuevoContexto();
        var producto = Guid.CreateVersion7();
        var presentacion = Guid.CreateVersion7();
        await contexto.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO Producto (Id, Nombre, NombreBusqueda, PrecioVentaCentavos, Activo, FechaCreacion, FechaModificacion)
            VALUES ({producto}, 'Libreta', 'libreta', 0, 1, '2026-12-03', '2026-12-03');
            INSERT INTO Presentacion (Id, ProductoId, StockActual, CostoCentavos)
            VALUES ({presentacion}, {producto}, 0, 0);
            """,
            Cancelacion);

        await Should.ThrowAsync<Microsoft.Data.Sqlite.SqliteException>(() => contexto.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO MovimientoInventario (Id, PresentacionId, Tipo, Cantidad, CostoUnitarioCentavos, StockResultante,
                                              CostoPromedioResultanteCentavos, Fecha, VentaId)
            VALUES ({Guid.CreateVersion7()}, {presentacion}, 3, -1, 0, 0, 0, '2026-12-03', {Guid.CreateVersion7()})
            """,
            Cancelacion));
    }

    [Fact]
    public async Task ElementoNuevo_SeGuardaYSeLeeIgual()
    {
        await using var baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();
        await using (var contexto = baseDeDatos.NuevoContexto())
        {
            contexto.CanalesVenta.Add(new CanalVenta("Facebook", 4, esVirtual: true));
            await contexto.SaveChangesAsync(Cancelacion);
        }

        await using var lectura = baseDeDatos.NuevoContexto();
        var canal = await lectura.CanalesVenta.SingleAsync(c => c.Nombre == "Facebook", Cancelacion);

        canal.Id.ShouldNotBe(Guid.Empty);
        new[] { CatalogosIniciales.Tienda, CatalogosIniciales.WhatsApp, CatalogosIniciales.RedesSociales }.ShouldNotContain(canal.Id);
        canal.Activo.ShouldBeTrue();
        canal.EsVirtual.ShouldBeTrue();
    }
}
