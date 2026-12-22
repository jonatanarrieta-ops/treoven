using Ledger.Domain.Configuracion;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Ledger.Infrastructure.Persistencia.Configuraciones;

// Datos iniciales de cada lista. Los Id son fijos (CatalogosIniciales) porque EF Core los necesita para mantener estos
// datos entre migraciones; el negocio puede renombrarlos, reordenarlos o desactivarlos después. Las categorías
// empiezan vacías: cada negocio crea las suyas.

public sealed class CategoriaConfiguration : CatalogoConfiguration<Categoria>;

public sealed class MetodoPagoConfiguration : CatalogoConfiguration<MetodoPago>
{
    public override void Configure(EntityTypeBuilder<MetodoPago> builder)
    {
        base.Configure(builder);
        builder.HasData(
            new { Id = CatalogosIniciales.Efectivo, Nombre = "Efectivo", Activo = true, Orden = 1, EsEfectivo = true },
            new { Id = CatalogosIniciales.Nequi, Nombre = "Nequi", Activo = true, Orden = 2, EsEfectivo = false },
            new { Id = CatalogosIniciales.Daviplata, Nombre = "Daviplata", Activo = true, Orden = 3, EsEfectivo = false },
            new { Id = CatalogosIniciales.Transferencia, Nombre = "Transferencia", Activo = true, Orden = 4, EsEfectivo = false },
            new { Id = CatalogosIniciales.Tarjeta, Nombre = "Tarjeta", Activo = true, Orden = 5, EsEfectivo = false });
    }
}

public sealed class CanalVentaConfiguration : CatalogoConfiguration<CanalVenta>
{
    public override void Configure(EntityTypeBuilder<CanalVenta> builder)
    {
        base.Configure(builder);
        builder.HasData(
            new { Id = CatalogosIniciales.Tienda, Nombre = "Tienda", Activo = true, Orden = 1, EsVirtual = false },
            new { Id = CatalogosIniciales.WhatsApp, Nombre = "WhatsApp", Activo = true, Orden = 2, EsVirtual = true },
            new
            {
                Id = CatalogosIniciales.RedesSociales, Nombre = "Redes sociales", Activo = true, Orden = 3, EsVirtual = true,
            });
    }
}
