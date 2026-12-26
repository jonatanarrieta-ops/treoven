using Treoven.Domain.Configuracion;
using Treoven.Domain.Productos;
using Treoven.Domain.Ventas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Treoven.Infrastructure.Persistencia.Configuraciones;

public sealed class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    public void Configure(EntityTypeBuilder<Cliente> builder)
    {
        builder.Property(c => c.Nombre).HasMaxLength(Cliente.LongitudMaximaNombre);
        builder.Property(c => c.NombreBusqueda).HasMaxLength(Cliente.LongitudMaximaNombre);
        builder.HasIndex(c => c.NombreBusqueda).IsUnique();
        builder.Property(c => c.Contacto).HasMaxLength(Cliente.LongitudMaximaContacto);
    }
}

public sealed class VentaConfiguration : IEntityTypeConfiguration<Venta>
{
    public void Configure(EntityTypeBuilder<Venta> builder)
    {
        builder.ToTable(tabla =>
        {
            tabla.HasCheckConstraint("CK_Venta_Montos", "\"TotalBrutoCentavos\" >= 0 AND \"ComisionCentavos\" >= 0");
            tabla.HasCheckConstraint(
                "CK_Venta_Saldo", "\"SaldoCentavos\" >= 0 AND \"SaldoCentavos\" <= \"TotalBrutoCentavos\"");
            tabla.HasCheckConstraint("CK_Venta_Condicion", "\"Condicion\" IN (1, 2)");
            tabla.HasCheckConstraint("CK_Venta_Numero", "\"Numero\" > 0");
        });

        builder.HasIndex(v => v.Numero).IsUnique();
        builder.Ignore(v => v.Neto);
        builder.HasOne(v => v.Cliente).WithMany().HasForeignKey(v => v.ClienteId);
        builder.HasOne<CanalVenta>().WithMany().HasForeignKey(v => v.CanalVentaId);
        builder.HasMany(v => v.Lineas).WithOne().HasForeignKey(l => l.VentaId);
        builder.HasMany(v => v.Pagos).WithOne().HasForeignKey(p => p.VentaId);
        builder.HasIndex(v => v.Fecha);
        builder.HasIndex(v => v.ClienteId);
        builder.Property(v => v.MotivoAnulacion).HasMaxLength(Venta.LongitudMaximaMotivo);
    }
}

public sealed class VentaLineaConfiguration : IEntityTypeConfiguration<VentaLinea>
{
    public void Configure(EntityTypeBuilder<VentaLinea> builder)
    {
        builder.ToTable(tabla =>
        {
            tabla.HasCheckConstraint("CK_VentaLinea_Cantidad", "\"Cantidad\" > 0");
            tabla.HasCheckConstraint(
                "CK_VentaLinea_Precios", "\"PrecioUnitarioCentavos\" >= 0 AND \"CostoUnitarioCentavos\" >= 0");
        });

        builder.Property(l => l.NombreProducto).HasMaxLength(Producto.LongitudMaximaNombre);
        builder.HasOne<Presentacion>().WithMany().HasForeignKey(l => l.PresentacionId);
    }
}

public sealed class PagoConfiguration : IEntityTypeConfiguration<Pago>
{
    public void Configure(EntityTypeBuilder<Pago> builder)
    {
        builder.ToTable(tabla => tabla.HasCheckConstraint("CK_Pago_Monto", "\"MontoCentavos\" > 0"));

        builder.HasOne<MetodoPago>().WithMany().HasForeignKey(p => p.MetodoPagoId);
        builder.HasIndex(p => p.Fecha);
        builder.HasIndex(p => p.Registrado);
        builder.Property(p => p.Nota).HasMaxLength(Pago.LongitudMaximaNota);
        builder.Property(p => p.MotivoAnulacion).HasMaxLength(Pago.LongitudMaximaMotivo);
    }
}
