using Ivranoq.Domain.Balance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ivranoq.Infrastructure.Persistencia.Configuraciones;

public sealed class BalanceGuardadoConfiguration : IEntityTypeConfiguration<BalanceGuardado>
{
    public void Configure(EntityTypeBuilder<BalanceGuardado> builder)
    {
        builder.HasIndex(b => new { b.Desde, b.Hasta }).IsUnique();
        builder.OwnsOne(b => b.Indicadores, indicadores =>
        {
            indicadores.Ignore(i => i.VentasNetas);
            indicadores.Ignore(i => i.UtilidadBruta);
            indicadores.Ignore(i => i.Gastos);
            indicadores.Ignore(i => i.UtilidadNeta);
            indicadores.Ignore(i => i.TieneMovimientos);
            indicadores.Property(i => i.UnidadesEnStock).HasColumnName("UnidadesEnStock");
        });
        builder.Navigation(b => b.Indicadores).IsRequired();
    }
}
