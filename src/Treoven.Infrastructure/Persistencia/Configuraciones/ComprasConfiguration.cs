using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Treoven.Domain.Compras;
using Treoven.Domain.Productos;

namespace Treoven.Infrastructure.Persistencia.Configuraciones;

public sealed class ProveedorConfiguration : IEntityTypeConfiguration<Proveedor>
{
    public void Configure(EntityTypeBuilder<Proveedor> builder)
    {
        builder.Property(p => p.Nombre).HasMaxLength(Proveedor.LongitudMaximaNombre);
        builder.Property(p => p.NombreBusqueda).HasMaxLength(Proveedor.LongitudMaximaNombre);
        builder.HasIndex(p => p.NombreBusqueda).IsUnique();
        builder.Property(p => p.Contacto).HasMaxLength(Proveedor.LongitudMaximaContacto);
    }
}

public sealed class CompraConfiguration : IEntityTypeConfiguration<Compra>
{
    public void Configure(EntityTypeBuilder<Compra> builder)
    {
        builder.ToTable(tabla =>
        {
            tabla.HasCheckConstraint("CK_Compra_Cargos", "\"CargosAdicionalesCentavos\" >= 0");
            tabla.HasCheckConstraint("CK_Compra_Numero", "\"Numero\" > 0");
        });

        builder.HasIndex(c => c.Numero).IsUnique();
        builder.HasOne(c => c.Proveedor).WithMany().HasForeignKey(c => c.ProveedorId);
        builder.HasMany(c => c.Lineas).WithOne().HasForeignKey(l => l.CompraId);
        builder.HasIndex(c => c.Fecha);
        builder.Property(c => c.Nota).HasMaxLength(Compra.LongitudMaximaNota);
        builder.Property(c => c.MotivoAnulacion).HasMaxLength(Compra.LongitudMaximaMotivo);
    }
}

public sealed class CompraLineaConfiguration : IEntityTypeConfiguration<CompraLinea>
{
    public void Configure(EntityTypeBuilder<CompraLinea> builder)
    {
        builder.ToTable(tabla =>
        {
            tabla.HasCheckConstraint("CK_CompraLinea_Cantidad", "\"Cantidad\" > 0");
            tabla.HasCheckConstraint(
                "CK_CompraLinea_Costos", "\"CostoUnitarioCentavos\" >= 0 AND \"CostoUnitarioFinalCentavos\" >= 0");
        });

        builder.HasOne<Presentacion>().WithMany().HasForeignKey(l => l.PresentacionId);
    }
}
