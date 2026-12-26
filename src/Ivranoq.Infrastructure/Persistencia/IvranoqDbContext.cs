using Ivranoq.Domain.Balance;
using Ivranoq.Domain.Caja;
using Ivranoq.Domain.Common;
using Ivranoq.Domain.Compras;
using Ivranoq.Domain.Configuracion;
using Ivranoq.Domain.Gastos;
using Ivranoq.Domain.Inventario;
using Ivranoq.Domain.Productos;
using Ivranoq.Domain.Seguridad;
using Ivranoq.Domain.Ventas;
using Ivranoq.Infrastructure.Persistencia.Conversiones;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Ivranoq.Infrastructure.Persistencia;

public sealed class IvranoqDbContext(DbContextOptions<IvranoqDbContext> options) : DbContext(options)
{
    private const string SufijoCentavos = "Centavos";
    private const string SufijoPuntosBasicos = "PuntosBasicos";

    public DbSet<Categoria> Categorias => Set<Categoria>();

    public DbSet<MetodoPago> MetodosPago => Set<MetodoPago>();

    public DbSet<CanalVenta> CanalesVenta => Set<CanalVenta>();

    public DbSet<Acceso> Accesos => Set<Acceso>();

    public DbSet<ConfiguracionNegocio> ConfiguracionesNegocio => Set<ConfiguracionNegocio>();

    public DbSet<Producto> Productos => Set<Producto>();

    public DbSet<Presentacion> Presentaciones => Set<Presentacion>();

    public DbSet<MovimientoInventario> MovimientosInventario => Set<MovimientoInventario>();

    public DbSet<Proveedor> Proveedores => Set<Proveedor>();

    public DbSet<Compra> Compras => Set<Compra>();

    public DbSet<Cliente> Clientes => Set<Cliente>();

    public DbSet<Venta> Ventas => Set<Venta>();

    public DbSet<Gasto> Gastos => Set<Gasto>();

    public DbSet<BalanceGuardado> BalancesGuardados => Set<BalanceGuardado>();

    public DbSet<CajaDiaria> CajasDiarias => Set<CajaDiaria>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Money>().HaveConversion<MoneyConverter>();
        configurationBuilder.Properties<Percentage>().HaveConversion<PercentageConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IvranoqDbContext).Assembly);
        AplicarConvencionesDelProyecto(modelBuilder);
    }

    private static void AplicarConvencionesDelProyecto(ModelBuilder modelBuilder)
    {
        foreach (var entidad in modelBuilder.Model.GetEntityTypes())
        {
            // Un tipo propio (como los indicadores de un balance) vive en la tabla de su dueño y usa su clave.
            if (!entidad.IsOwned())
            {
                entidad.SetTableName(entidad.ClrType.Name);

                // Aquí aún aparecen tipos sin clave (SecretoProtegido) que EF termina guardando como propiedades compuestas.
                if (entidad.FindPrimaryKey() is { } clave)
                {
                    clave.Properties.Single().ValueGenerated = ValueGenerated.Never;
                }
            }

            var sinNombrePropio = entidad.GetProperties().Where(p => p.FindAnnotation(RelationalAnnotationNames.ColumnName) is null);
            foreach (var propiedad in sinNombrePropio)
            {
                var tipo = Nullable.GetUnderlyingType(propiedad.ClrType) ?? propiedad.ClrType;
                if (tipo == typeof(Money))
                {
                    propiedad.SetColumnName(propiedad.Name + SufijoCentavos);
                }
                else if (tipo == typeof(Percentage))
                {
                    propiedad.SetColumnName(propiedad.Name + SufijoPuntosBasicos);
                }
            }

            foreach (var relacion in entidad.GetForeignKeys())
            {
                // Nada se borra en cascada, para no perder el historial contable.
                relacion.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }
}
