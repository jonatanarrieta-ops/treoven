using Ledger.Domain.Configuracion;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ledger.Infrastructure.Persistencia.Configuraciones;

// Datos iniciales de cada lista. Los Id son fijos porque EF Core los necesita para mantener estos datos entre
// migraciones; el negocio puede renombrarlos, reordenarlos o desactivarlos después. Las categorías empiezan vacías:
// cada negocio crea las suyas.

public sealed class CategoriaConfiguration : CatalogoConfiguration<Categoria>;

public sealed class MetodoPagoConfiguration : CatalogoConfiguration<MetodoPago>
{
    public override void Configure(EntityTypeBuilder<MetodoPago> builder)
    {
        base.Configure(builder);
        builder.HasData(
            new { Id = 1, Nombre = "Efectivo", Activo = true, Orden = 1 },
            new { Id = 2, Nombre = "Nequi", Activo = true, Orden = 2 },
            new { Id = 3, Nombre = "Daviplata", Activo = true, Orden = 3 },
            new { Id = 4, Nombre = "Transferencia", Activo = true, Orden = 4 },
            new { Id = 5, Nombre = "Tarjeta", Activo = true, Orden = 5 });
    }
}

public sealed class CanalVentaConfiguration : CatalogoConfiguration<CanalVenta>
{
    public override void Configure(EntityTypeBuilder<CanalVenta> builder)
    {
        base.Configure(builder);
        builder.HasData(
            new { Id = 1, Nombre = "Tienda", Activo = true, Orden = 1, EsVirtual = false },
            new { Id = 2, Nombre = "WhatsApp", Activo = true, Orden = 2, EsVirtual = true },
            new { Id = 3, Nombre = "Redes sociales", Activo = true, Orden = 3, EsVirtual = true });
    }
}
