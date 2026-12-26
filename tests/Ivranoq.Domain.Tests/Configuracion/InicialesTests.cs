using Ivranoq.Domain.Configuracion;

namespace Ivranoq.Domain.Tests.Configuracion;

public sealed class InicialesTests
{
    [Theory]
    [InlineData("Mi Negocio", "MN")]
    [InlineData("Miscelánea La Esquina", "ME")] // no cuentan: de, del, la, las, el, los, y
    [InlineData("Variedades", "V")]
    [InlineData("La 14", "1")]
    [InlineData("La Los", "LL")] // si solo hay conectores, se usan
    [InlineData("★ Moda", "M")] // solo cuentan palabras con letra o dígito inicial tras limpiar signos
    [InlineData("D'Marca éxito", "DÉ")]
    [InlineData("★", "★")] // sin letras ni dígitos: el primer carácter visible
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void De_TomaHastaDosIniciales(string? nombre, string esperado) => Iniciales.De(nombre).ShouldBe(esperado);
}
