using Ledger.Domain.Configuracion;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ledger.Infrastructure.Persistencia.Configuraciones;

public sealed class ProductoConfiguration : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> builder)
    {
        builder.ToTable(tabla =>
        {
            tabla.HasCheckConstraint("CK_Producto_StockActual", "\"StockActual\" >= 0");
            tabla.HasCheckConstraint("CK_Producto_Precios", "\"CostoCentavos\" >= 0 AND \"PrecioVentaCentavos\" >= 0");
        });

        builder.Property(p => p.Codigo)
            .HasMaxLength(Producto.LongitudMaximaCodigo)
            .UseCollation(Sqlite.SinDistinguirMayusculas);
        builder.HasIndex(p => p.Codigo).IsUnique();

        builder.Property(p => p.Nombre).HasMaxLength(Producto.LongitudMaximaNombre);
        builder.Property(p => p.NombreBusqueda).HasMaxLength(Producto.LongitudMaximaNombre);
        builder.HasIndex(p => p.NombreBusqueda);
        builder.HasIndex(p => p.Activo);

        builder.Property(p => p.ImagenId).HasMaxLength(32);

        builder.HasOne<Categoria>().WithMany().HasForeignKey(p => p.CategoriaId);
    }
}

public sealed class MovimientoInventarioConfiguration : IEntityTypeConfiguration<MovimientoInventario>
{
    public void Configure(EntityTypeBuilder<MovimientoInventario> builder)
    {
        builder.HasOne(m => m.Producto).WithMany().HasForeignKey(m => m.ProductoId);
        builder.HasOne(m => m.Compra).WithMany().HasForeignKey(m => m.CompraId);
        builder.HasOne(m => m.Venta).WithMany().HasForeignKey(m => m.VentaId);
        builder.HasIndex(m => new { m.ProductoId, m.Fecha });
        builder.Property(m => m.Motivo).HasMaxLength(MovimientoInventario.LongitudMaximaMotivo);
    }
}
