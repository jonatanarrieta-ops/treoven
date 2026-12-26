using Treoven.Domain.Configuracion;
using Treoven.Domain.Inventario;
using Treoven.Domain.Productos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Treoven.Infrastructure.Persistencia.Configuraciones;

public sealed class ProductoConfiguration : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> builder)
    {
        builder.ToTable(tabla => tabla.HasCheckConstraint("CK_Producto_Precios", "\"PrecioVentaCentavos\" >= 0"));

        // El producto siempre se lee con sus presentaciones, porque sin ellas no tiene código, stock ni precio real.
        builder.HasMany(p => p.Presentaciones).WithOne().HasForeignKey(p => p.ProductoId);
        builder.Navigation(p => p.Presentaciones).AutoInclude();

        builder.Property(p => p.Nombre).HasMaxLength(Producto.LongitudMaximaNombre);
        builder.Property(p => p.NombreBusqueda).HasMaxLength(Producto.LongitudMaximaNombre);
        builder.HasIndex(p => p.NombreBusqueda);
        builder.HasIndex(p => p.Activo);

        builder.Property(p => p.ImagenId).HasMaxLength(32);

        builder.HasOne<Categoria>().WithMany().HasForeignKey(p => p.CategoriaId);
    }
}

public sealed class PresentacionConfiguration : IEntityTypeConfiguration<Presentacion>
{
    public void Configure(EntityTypeBuilder<Presentacion> builder)
    {
        builder.ToTable(tabla =>
        {
            tabla.HasCheckConstraint("CK_Presentacion_StockActual", "\"StockActual\" >= 0");
            tabla.HasCheckConstraint("CK_Presentacion_Costo", "\"CostoCentavos\" >= 0");
        });

        builder.Property(p => p.Codigo)
            .HasMaxLength(Producto.LongitudMaximaCodigo)
            .UseCollation(Sqlite.SinDistinguirMayusculas);
        builder.HasIndex(p => p.Codigo).IsUnique();
    }
}

public sealed class MovimientoInventarioConfiguration : IEntityTypeConfiguration<MovimientoInventario>
{
    public void Configure(EntityTypeBuilder<MovimientoInventario> builder)
    {
        builder.HasOne(m => m.Presentacion).WithMany().HasForeignKey(m => m.PresentacionId);
        builder.HasOne(m => m.Compra).WithMany().HasForeignKey(m => m.CompraId);
        builder.HasOne(m => m.Venta).WithMany().HasForeignKey(m => m.VentaId);
        builder.HasIndex(m => new { m.PresentacionId, m.Fecha });
        builder.Property(m => m.Motivo).HasMaxLength(MovimientoInventario.LongitudMaximaMotivo);
    }
}
