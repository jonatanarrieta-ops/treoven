using Treoven.Desktop.Gastos;

namespace Treoven.Desktop.Tests.Gastos;

public sealed class GastoPorRegistrarTests
{
    [Fact]
    public void Tomar_EntregaElPedidoUnaSolaVez()
    {
        var porRegistrar = new GastoPorRegistrar();
        porRegistrar.Tomar().ShouldBeFalse();

        porRegistrar.Pedir();

        porRegistrar.Tomar().ShouldBeTrue();
        porRegistrar.Tomar().ShouldBeFalse();
    }
}
