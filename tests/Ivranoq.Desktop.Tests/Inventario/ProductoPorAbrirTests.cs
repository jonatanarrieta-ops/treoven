using Ivranoq.Desktop.Inventario;

namespace Ivranoq.Desktop.Tests.Inventario;

public sealed class ProductoPorAbrirTests
{
    [Fact]
    public void Tomar_EntregaLoUltimoPedidoUnaSolaVez()
    {
        var porAbrir = new ProductoPorAbrir();
        porAbrir.Tomar().ShouldBeNull();
        var id = Guid.CreateVersion7();

        porAbrir.Pedir(Guid.CreateVersion7());
        porAbrir.Pedir(id, ajustar: true);

        porAbrir.Tomar().ShouldBe((id, true));
        porAbrir.Tomar().ShouldBeNull();
    }
}
