using Treoven.Domain.Compras;

namespace Treoven.Domain.Tests.Compras;

public sealed class ProveedorTests
{
    [Fact]
    public void Crear_ContactoOpcional()
    {
        Proveedor.Crear(" Temu ", "  ").Valor.ShouldSatisfyAllConditions(
            p => p.Nombre.ShouldBe("Temu"),
            p => p.Contacto.ShouldBeNull());
        Proveedor.Crear(" ", null).Error.ShouldBe("Escriba el nombre del proveedor.");
    }
}
