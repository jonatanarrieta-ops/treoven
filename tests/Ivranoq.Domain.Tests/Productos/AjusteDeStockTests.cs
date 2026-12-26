using Ivranoq.Domain.Common;
using Ivranoq.Domain.Inventario;
using Ivranoq.Domain.Productos;

namespace Ivranoq.Domain.Tests.Productos;

public sealed class AjusteDeStockTests
{
    private static readonly DateTime Fecha = new(2026, 12, 3, 9, 0, 0);

    private static Producto ConStock(int stock)
    {
        var producto = Producto.Crear(
            new DatosDeProducto(null, "Libreta larga", null, Money.De(15_600m), Money.De(48_000m), null), Fecha).Valor;
        if (stock > 0)
        {
            producto.RegistrarStockInicial(stock, Fecha);
        }

        return producto;
    }

    [Fact]
    public void Ajustar_Positivo_SumaYRegistraUnaEntrada()
    {
        var producto = ConStock(5);

        var movimiento = producto.Ajustar(2, " Conteo físico ", Fecha).Valor;

        producto.StockActual.ShouldBe(7);
        movimiento.Tipo.ShouldBe(TipoMovimiento.AjustePositivo);
        movimiento.Cantidad.ShouldBe(2);
        movimiento.StockResultante.ShouldBe(7);
        movimiento.Motivo.ShouldBe("Conteo físico");
        movimiento.CostoUnitario.ShouldBe(Money.De(15_600m));
    }

    [Fact]
    public void Ajustar_Negativo_RestaYRegistraUnaSalida()
    {
        var producto = ConStock(5);

        var movimiento = producto.Ajustar(-1, "Daño", Fecha).Valor;

        producto.StockActual.ShouldBe(4);
        movimiento.Tipo.ShouldBe(TipoMovimiento.AjusteNegativo);
        movimiento.Cantidad.ShouldBe(-1);
        movimiento.StockResultante.ShouldBe(4);
    }

    [Fact]
    public void Ajustar_HastaCero_SePermite()
    {
        var producto = ConStock(3);

        producto.Ajustar(-3, "Pérdida", Fecha).EsExitoso.ShouldBeTrue();
        producto.StockActual.ShouldBe(0);
    }

    [Fact]
    public void Ajustar_MasDeLoQueHay_FallaSinCambiarElStock()
    {
        var producto = ConStock(2);

        var resultado = producto.Ajustar(-3, "Pérdida", Fecha);

        resultado.Error.ShouldBe("No se pueden sacar 3 unidades: solo hay 2.");
        producto.StockActual.ShouldBe(2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Ajustar_SinMotivo_Falla(string? motivo)
    {
        ConStock(2).Ajustar(1, motivo, Fecha).Error.ShouldBe("Escriba el motivo del ajuste.");
    }

    [Fact]
    public void Ajustar_MotivoDemasiadoLargo_Falla()
    {
        ConStock(2).Ajustar(1, new string('a', 201), Fecha).EsExitoso.ShouldBeFalse();
    }

    [Fact]
    public void Ajustar_CantidadCero_Falla()
    {
        ConStock(2).Ajustar(0, "Conteo", Fecha).Error.ShouldBe("Escriba cuántas unidades entran o salen.");
    }

    [Fact]
    public void Ajustar_SinStockInicial_PuedeSumar()
    {
        var producto = ConStock(0);

        producto.Ajustar(4, "Llegó mercancía sin registrar", Fecha).EsExitoso.ShouldBeTrue();
        producto.StockActual.ShouldBe(4);
    }
}
