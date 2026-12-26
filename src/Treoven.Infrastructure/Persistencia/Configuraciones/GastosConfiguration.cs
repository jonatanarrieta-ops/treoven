using Treoven.Domain.Gastos;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Treoven.Infrastructure.Persistencia.Configuraciones;

public sealed class GastoConfiguration : IEntityTypeConfiguration<Gasto>
{
    public void Configure(EntityTypeBuilder<Gasto> builder)
    {
        builder.ToTable(tabla =>
        {
            tabla.HasCheckConstraint("CK_Gasto_Valor", "\"ValorCentavos\" > 0");
            tabla.HasCheckConstraint("CK_Gasto_Tipo", "\"Tipo\" IN (1, 2)");
        });

        builder.Property(g => g.Concepto).HasMaxLength(Gasto.LongitudMaximaConcepto);
        builder.Property(g => g.Nota).HasMaxLength(Gasto.LongitudMaximaNota);
        builder.HasOne(g => g.Proveedor).WithMany().HasForeignKey(g => g.ProveedorId);
        builder.HasIndex(g => new { g.Fecha, g.Tipo });
        builder.HasIndex(g => g.Registrado);
    }
}
