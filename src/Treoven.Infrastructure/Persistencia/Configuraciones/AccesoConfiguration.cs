using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Treoven.Domain.Seguridad;

namespace Treoven.Infrastructure.Persistencia.Configuraciones;

public sealed class AccesoConfiguration : IEntityTypeConfiguration<Acceso>
{
    public void Configure(EntityTypeBuilder<Acceso> builder)
    {
        builder.ToTable(tabla => tabla.HasCheckConstraint("CK_Acceso_FilaUnica", Sqlite.IdIgualA(Acceso.IdUnico)));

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
