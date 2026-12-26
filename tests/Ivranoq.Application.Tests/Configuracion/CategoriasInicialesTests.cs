using Ivranoq.Application.Configuracion;
using Ivranoq.Domain.Common;
using Ivranoq.Domain.Configuracion;

namespace Ivranoq.Application.Tests.Configuracion;

public sealed class CategoriasInicialesTests
{
    [Theory]
    [InlineData(TipoDeTienda.Ropa)]
    [InlineData(TipoDeTienda.Calzado)]
    [InlineData(TipoDeTienda.RopaYCalzado)]
    [InlineData(TipoDeTienda.General)]
    public void De_CadaTipo_NoRepiteNiExcedeElLargoMaximo(TipoDeTienda tipo)
    {
        var categorias = CategoriasIniciales.De(tipo);

        categorias.ShouldNotBeEmpty();
        categorias.Select(TextoDeBusqueda.Normalizar).ShouldBeUnique();
        categorias.ShouldAllBe(nombre => ElementoDeCatalogo.ValidarNombre(nombre).EsExitoso);
    }
}
