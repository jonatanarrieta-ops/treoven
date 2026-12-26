using Treoven.Domain.Configuracion;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Treoven.Infrastructure.Persistencia.Configuraciones;

public sealed class ConfiguracionNegocioConfiguration : IEntityTypeConfiguration<ConfiguracionNegocio>
{
    public void Configure(EntityTypeBuilder<ConfiguracionNegocio> builder)
    {
        // La paleta no lleva restricción para que agregar una no exija una migración (ADR-0007).
        builder.ToTable(tabla =>
        {
            tabla.HasCheckConstraint(
                "CK_ConfiguracionNegocio_FilaUnica", Sqlite.IdIgualA(ConfiguracionNegocio.IdUnico));
            tabla.HasCheckConstraint("CK_ConfiguracionNegocio_FormatoDelRecibo", "FormatoDelRecibo IN (1, 2)");
        });

        builder.Property(c => c.NombreNegocio).HasMaxLength(ConfiguracionNegocio.LongitudMaximaNombre);
        builder.Property(c => c.Documento).HasMaxLength(ConfiguracionNegocio.LongitudMaximaDocumento);
        builder.Property(c => c.Telefono).HasMaxLength(ConfiguracionNegocio.LongitudMaximaTelefono);
        builder.Property(c => c.Direccion).HasMaxLength(ConfiguracionNegocio.LongitudMaximaDireccion);
        builder.Property(c => c.MensajeDelRecibo).HasMaxLength(ConfiguracionNegocio.LongitudMaximaMensaje);
        builder.Property(c => c.Logo).HasMaxLength(80);
    }
}
