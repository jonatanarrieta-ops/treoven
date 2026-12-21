using Ledger.Domain.Configuracion;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ledger.Infrastructure.Persistencia.Configuraciones;

public sealed class ConfiguracionNegocioConfiguration : IEntityTypeConfiguration<ConfiguracionNegocio>
{
    public void Configure(EntityTypeBuilder<ConfiguracionNegocio> builder)
    {
        builder.ToTable(tabla => tabla.HasCheckConstraint(
            "CK_ConfiguracionNegocio_FilaUnica", Sqlite.IdIgualA(ConfiguracionNegocio.IdUnico)));

        builder.Property(c => c.NombreNegocio).HasMaxLength(ConfiguracionNegocio.LongitudMaximaNombre);
        builder.Property(c => c.Documento).HasMaxLength(ConfiguracionNegocio.LongitudMaximaDocumento);
        builder.Property(c => c.Telefono).HasMaxLength(ConfiguracionNegocio.LongitudMaximaTelefono);
        builder.Property(c => c.Direccion).HasMaxLength(ConfiguracionNegocio.LongitudMaximaDireccion);
        builder.Property(c => c.Logo).HasMaxLength(80);
    }
}
