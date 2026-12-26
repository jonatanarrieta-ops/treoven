using Ivranoq.Domain.Seguridad;

namespace Ivranoq.Domain.Tests.Seguridad;

public sealed class CodigoRecuperacionTests
{
    private const string Simbolos = "ABCDEFGHJKMNPQRSTUVW";

    [Fact]
    public void Formatear_AgrupaDeACinco()
    {
        CodigoRecuperacion.Formatear(Simbolos).ShouldBe("ABCDE-FGHJK-MNPQR-STUVW");
    }

    [Fact]
    public void Formatear_ConLongitudIncorrecta_Lanza()
    {
        Should.Throw<ArgumentException>(() => CodigoRecuperacion.Formatear("ABC"));
    }

    [Theory]
    [InlineData("ABCDE-FGHJK-MNPQR-STUVW")]
    [InlineData("abcde-fghjk-mnpqr-stuvw")]
    [InlineData(" ABCDE FGHJK  MNPQR STUVW ")]
    [InlineData("ABCDEFGHJKMNPQRSTUVW")]
    public void Normalizar_IgnoraGuionesEspaciosYMayusculas(string escrito)
    {
        CodigoRecuperacion.Normalizar(escrito).ShouldBe(Simbolos);
    }

    [Fact]
    public void Normalizar_Nulo_DevuelveVacio()
    {
        CodigoRecuperacion.Normalizar(null).ShouldBeEmpty();
    }

    [Fact]
    public void Alfabeto_NoTieneSimbolosQueSeConfunden()
    {
        CodigoRecuperacion.Alfabeto.ShouldNotContain('0');
        CodigoRecuperacion.Alfabeto.ShouldNotContain('O');
        CodigoRecuperacion.Alfabeto.ShouldNotContain('1');
        CodigoRecuperacion.Alfabeto.ShouldNotContain('I');
        CodigoRecuperacion.Alfabeto.ShouldNotContain('L');
    }
}
