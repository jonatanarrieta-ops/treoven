using Treoven.Domain.Common;
using Treoven.Domain.Configuracion;
using Treoven.Domain.Productos;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Treoven.Infrastructure.Tests.Persistencia;

public sealed class IdentificadoresTests : IAsyncLifetime
{
    private static readonly DateTime Ahora = new(2026, 12, 21, 10, 0, 0);

    private BaseDeDatosEnMemoria _baseDeDatos = null!;

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _baseDeDatos = await BaseDeDatosEnMemoria.CrearAsync();

    public ValueTask DisposeAsync() => _baseDeDatos.DisposeAsync();

    [Fact]
    public void Ninguna_clave_la_genera_EF()
    {
        using var contexto = _baseDeDatos.NuevoContexto();
        foreach (var entidad in contexto.Model.GetEntityTypes().Where(e => !e.IsOwned()))
        {
            entidad.FindPrimaryKey()!.Properties.Single().ValueGenerated.ShouldBe(ValueGenerated.Never, entidad.Name);
        }
    }

    [Fact]
    public async Task El_Id_se_conserva_al_guardar_y_leer()
    {
        var producto = Producto.Crear(
            new DatosDeProducto(null, "Termo acero", CategoriaId: null, Money.De(10_000m), Money.De(20_000m), null),
            Ahora).Valor!;
        var id = producto.Id;

        await using (var contexto = _baseDeDatos.NuevoContexto())
        {
            contexto.Productos.Add(producto);
            await contexto.SaveChangesAsync(Cancelacion);
        }

        await using var otroContexto = _baseDeDatos.NuevoContexto();
        var leido = await otroContexto.Productos.SingleAsync(Cancelacion);
        leido.Id.ShouldBe(id);
    }

    [Fact]
    public async Task La_configuracion_del_negocio_solo_admite_su_Id_fijo()
    {
        await using var contexto = _baseDeDatos.NuevoContexto();
        contexto.ConfiguracionesNegocio.Add(ConfiguracionNegocio.Crear("Papelería").Valor!);
        await contexto.SaveChangesAsync(Cancelacion);

        var error = await Should.ThrowAsync<SqliteException>(() => contexto.Database.ExecuteSqlAsync(
            $"""
             INSERT INTO ConfiguracionNegocio (Id, NombreNegocio, FormatoDelRecibo, Paleta, AsistenteCompletado)
             VALUES ({Guid.CreateVersion7()}, 'Otra', 1, 1, 0)
             """,
            Cancelacion));
        error.Message.ShouldContain("CK_ConfiguracionNegocio_FilaUnica");
    }
}
