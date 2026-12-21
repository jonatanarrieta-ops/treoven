using Ledger.Domain.Seguridad;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ledger.Infrastructure.Persistencia.Configuraciones;

public sealed class AccesoConfiguration : IEntityTypeConfiguration<Acceso>
{
    public void Configure(EntityTypeBuilder<Acceso> builder)
    {
        // La base misma impide una segunda fila: el primer registro recibe Id 1 y cualquier otro fallaría.
        builder.ToTable(tabla => tabla.HasCheckConstraint("CK_Acceso_FilaUnica", "\"Id\" = 1"));

        builder.ComplexProperty(a => a.Contrasena, secreto =>
        {
            secreto.Property(s => s.Hash).HasColumnName("HashContrasena");
            secreto.Property(s => s.Sal).HasColumnName("SalContrasena");
            secreto.Property(s => s.Iteraciones).HasColumnName("IteracionesContrasena");
        });

        builder.ComplexProperty(a => a.CodigoRecuperacion, secreto =>
        {
            secreto.Property(s => s.Hash).HasColumnName("HashCodigoRecuperacion");
            secreto.Property(s => s.Sal).HasColumnName("SalCodigoRecuperacion");
            secreto.Property(s => s.Iteraciones).HasColumnName("IteracionesCodigoRecuperacion");
        });
    }
}
