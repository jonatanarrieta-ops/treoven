using Treoven.Domain.Caja;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Treoven.Infrastructure.Persistencia.Configuraciones;

public sealed class CajaDiariaConfiguration : IEntityTypeConfiguration<CajaDiaria>
{
    public void Configure(EntityTypeBuilder<CajaDiaria> builder)
    {
        builder.ToTable(tabla => tabla.HasCheckConstraint("CK_CajaDiaria_Base", "\"BaseCentavos\" >= 0"));

        builder.HasIndex(c => c.Dia).IsUnique();
        builder.Property(c => c.Nota).HasMaxLength(CajaDiaria.LongitudMaximaNota);
        builder.HasMany(c => c.Movimientos).WithOne().HasForeignKey(m => m.CajaId);

        // Las columnas llevan nombre propio porque la base de la cuenta guardada chocaría con la de la caja.
        builder.OwnsOne(c => c.Cierre, cierre =>
        {
            cierre.Ignore(c => c.Esperado);
            cierre.Property(c => c.Base).HasColumnName("CierreBaseCentavos");
            cierre.Property(c => c.Ventas).HasColumnName("CierreVentasCentavos");
            cierre.Property(c => c.Abonos).HasColumnName("CierreAbonosCentavos");
            cierre.Property(c => c.Gastos).HasColumnName("CierreGastosCentavos");
            cierre.Property(c => c.Entradas).HasColumnName("CierreEntradasCentavos");
            cierre.Property(c => c.Retiros).HasColumnName("CierreRetirosCentavos");
            cierre.Property(c => c.Devoluciones).HasColumnName("CierreDevolucionesCentavos");
        });
    }
}

public sealed class MovimientoDeCajaConfiguration : IEntityTypeConfiguration<MovimientoDeCaja>
{
    public void Configure(EntityTypeBuilder<MovimientoDeCaja> builder)
    {
        builder.ToTable(tabla =>
        {
            tabla.HasCheckConstraint("CK_MovimientoDeCaja_Valor", "\"ValorCentavos\" > 0");
            tabla.HasCheckConstraint("CK_MovimientoDeCaja_Tipo", "\"Tipo\" IN (1, 2)");
        });

        builder.Property(m => m.Motivo).HasMaxLength(MovimientoDeCaja.LongitudMaximaMotivo);
    }
}
