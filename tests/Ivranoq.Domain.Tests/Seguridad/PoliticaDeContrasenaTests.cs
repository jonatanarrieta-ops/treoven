using Ivranoq.Domain.Seguridad;

namespace Ivranoq.Domain.Tests.Seguridad;

public sealed class PoliticaDeContrasenaTests
{
    [Theory]
    [InlineData("caja2026")]
    [InlineData("una frase larga y fácil de recordar")]
    public void Validar_ContrasenaValidaYConfirmada_EsExitoso(string contrasena)
    {
        PoliticaDeContrasena.Validar(contrasena, contrasena).EsExitoso.ShouldBeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1234567")]
    public void Validar_MuyCorta_Falla(string? contrasena)
    {
        var resultado = PoliticaDeContrasena.Validar(contrasena, contrasena);

        resultado.EsExitoso.ShouldBeFalse();
        resultado.Error!.ShouldContain("al menos 8");
    }

    [Fact]
    public void Validar_De128Caracteres_EsExitoso()
    {
        string contrasena = new('a', 128);

        PoliticaDeContrasena.Validar(contrasena, contrasena).EsExitoso.ShouldBeTrue();
    }

    [Fact]
    public void Validar_MuyLarga_Falla()
    {
        string contrasena = new('a', PoliticaDeContrasena.LongitudMaxima + 1);

        PoliticaDeContrasena.Validar(contrasena, contrasena).EsExitoso.ShouldBeFalse();
    }

    [Fact]
    public void Validar_SoloEspacios_Falla()
    {
        PoliticaDeContrasena.Validar("        ", "        ").Error!.ShouldContain("espacios");
    }

    [Fact]
    public void Validar_ConfirmacionDistinta_Falla()
    {
        PoliticaDeContrasena.Validar("clave2026", "clave2025").Error!.ShouldContain("confirmación");
    }
}
