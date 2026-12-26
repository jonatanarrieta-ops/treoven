using Ivranoq.Domain.Ventas;
using Ivranoq.Infrastructure.Persistencia.Configuraciones;

namespace Ivranoq.Infrastructure.Tests.Persistencia;

internal static class FormasDePrueba
{
    public static readonly FormaDePago Efectivo = new(CatalogosIniciales.Efectivo, EnEfectivo: true);
    public static readonly FormaDePago Nequi = new(CatalogosIniciales.Nequi, EnEfectivo: false);
}
