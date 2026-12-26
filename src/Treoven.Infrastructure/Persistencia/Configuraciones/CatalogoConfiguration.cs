using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Treoven.Domain.Configuracion;

namespace Treoven.Infrastructure.Persistencia.Configuraciones;

public abstract class CatalogoConfiguration<T> : IEntityTypeConfiguration<T>
    where T : ElementoDeCatalogo
{
    public virtual void Configure(EntityTypeBuilder<T> builder)
    {
        builder.Property(e => e.Nombre)
            .HasMaxLength(ElementoDeCatalogo.LongitudMaximaNombre)
            .UseCollation(Sqlite.SinDistinguirMayusculas);

        builder.HasIndex(e => e.Nombre).IsUnique();
    }
}
