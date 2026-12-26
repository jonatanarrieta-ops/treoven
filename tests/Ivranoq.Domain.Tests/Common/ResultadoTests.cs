using Ivranoq.Domain.Common;

namespace Ivranoq.Domain.Tests.Common;

public sealed class ResultadoTests
{
    [Fact]
    public void Exito_NoTieneError()
    {
        var resultado = Resultado.Exito();

        resultado.EsExitoso.ShouldBeTrue();
        resultado.Error.ShouldBeNull();
    }

    [Fact]
    public void ExitoConValor_DevuelveElValor()
    {
        Resultado.Exito(42).Valor.ShouldBe(42);
    }

    [Fact]
    public void Fallo_TieneElMensaje()
    {
        var resultado = Resultado.Fallo("Algo no salió bien.");

        resultado.EsExitoso.ShouldBeFalse();
        resultado.Error.ShouldBe("Algo no salió bien.");
    }

    [Fact]
    public void FalloConValor_PedirElValor_Lanza()
    {
        var resultado = Resultado.Fallo<int>("Sin valor.");

        Should.Throw<InvalidOperationException>(() => resultado.Valor);
    }

    [Fact]
    public void Fallo_SinMensaje_Lanza()
    {
        Should.Throw<ArgumentException>(() => Resultado.Fallo(" "));
    }
}
