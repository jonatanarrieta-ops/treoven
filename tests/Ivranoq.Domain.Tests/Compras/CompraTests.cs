using System.Globalization;
using Ivranoq.Domain.Common;
using Ivranoq.Domain.Compras;
using Ivranoq.Domain.Inventario;
using Ivranoq.Domain.Productos;
using static Ivranoq.Domain.Tests.Compras.ComprasDePrueba;

namespace Ivranoq.Domain.Tests.Compras;

public sealed class CompraTests
{
    [Fact]
    public void Numero_SeAsignaUnaSolaVezYDebeSerPositivo()
    {
        var compra = Registrar(0m, new LineaDeCompra(Producto(1, 2_000m), 1, Money.De(2_000m)));

        compra.Numero.ShouldBe(0);
        Should.Throw<ArgumentOutOfRangeException>(() => compra.AsignarNumero(-1));
        compra.AsignarNumero(3);
        compra.Numero.ShouldBe(3);
        Should.Throw<InvalidOperationException>(() => compra.AsignarNumero(4));
        compra.Numero.ShouldBe(3);
    }

    [Fact]
    public void Registrar_SubeElStockYCalculaElCostoPromedio()
    {
        // Ejemplo de RF-COM-02: 10 unidades a $2.000 y llegan 10 a $2.400 -> $2.200.
        var producto = Producto(1, 2_000m, stock: 10);

        var (compra, movimientos) = Compra.Registrar(
            Temu, Hoy, "Pedido 123", Money.Cero, [new LineaDeCompra(producto, 10, Money.De(2_400m))], Ahora).Valor;

        producto.StockActual.ShouldBe(20);
        producto.Costo.ShouldBe(Money.De(2_200m));
        var movimiento = movimientos.Single();
        movimiento.Tipo.ShouldBe(TipoMovimiento.EntradaCompra);
        movimiento.Cantidad.ShouldBe(10);
        movimiento.CostoUnitario.ShouldBe(Money.De(2_400m));
        movimiento.Compra.ShouldBeSameAs(compra);
        compra.Nota.ShouldBe("Pedido 123");
        compra.Total.ShouldBe(Money.De(24_000m));
    }

    [Fact]
    public void Registrar_ProductoSinStock_TomaElCostoDeLaCompra()
    {
        var producto = Producto(1, 14_900m);

        Registrar(0, new LineaDeCompra(producto, 6, Money.De(15_600m)));

        producto.Costo.ShouldBe(Money.De(15_600m));
        producto.StockActual.ShouldBe(6);
    }

    [Fact]
    public void Registrar_ConCargos_LosRepartePorValorEnElPrecioReal()
    {
        // Subtotal $100.000: la línea 1 vale $60.000 (60 %) y la 2 $40.000 (40 %). Envío $10.000.
        var libreta = Producto(1, 10_000m);
        var termo = Producto(2, 10_000m);

        var compra = Registrar(10_000,
            new LineaDeCompra(libreta, 4, Money.De(15_000m)),
            new LineaDeCompra(termo, 5, Money.De(8_000m)));

        compra.Subtotal.ShouldBe(Money.De(100_000m));
        compra.Total.ShouldBe(Money.De(110_000m));
        compra.Lineas[0].CostoUnitarioFinal.ShouldBe(Money.De(16_500m));  // 15.000 + 6.000 / 4
        compra.Lineas[1].CostoUnitarioFinal.ShouldBe(Money.De(8_800m));   // 8.000 + 4.000 / 5
        libreta.Costo.ShouldBe(Money.De(16_500m));
        termo.Costo.ShouldBe(Money.De(8_800m));
    }

    [Fact]
    public void RepartirCargos_LaSumaEsExactaAunqueHayaRedondeo()
    {
        var reparto = Compra.RepartirCargos(
            Money.De(100m), [(Money.De(1m), 1), (Money.De(1m), 1), (Money.De(1m), 1)]);

        reparto.ShouldBe([Money.De(33.33m), Money.De(33.33m), Money.De(33.34m)]);
    }

    [Fact]
    public void RepartirCargos_SiTodoValeCero_PorUnidades()
    {
        var reparto = Compra.RepartirCargos(Money.De(30m), [(Money.Cero, 1), (Money.Cero, 2)]);

        reparto.ShouldBe([Money.De(10m), Money.De(20m)]);
    }

    [Fact]
    public void Registrar_SinLineas_Falla()
    {
        Compra.Registrar(Temu, Hoy, null, Money.Cero, [], Ahora).Error
            .ShouldBe("Agregue al menos un producto a la compra.");
    }

    [Theory]
    [InlineData("2062-12-24", "La fecha de la compra no puede ser posterior a este mes. Revísela.")]
    [InlineData("2027-01-01", "La fecha de la compra no puede ser posterior a este mes. Revísela.")]
    [InlineData("2026-12-31", null)]
    [InlineData("2025-06-01", null)]
    public void Registrar_ConFechaDeOtroMesQueNoHaLlegado_Falla(string fecha, string? error)
    {
        var producto = Producto(1, 1_000m);

        var resultado = Compra.Registrar(
            Temu, DateOnly.Parse(fecha, CultureInfo.InvariantCulture), null, Money.Cero,
            [new LineaDeCompra(producto, 1, Money.De(1_000m))], Ahora);

        resultado.Error.ShouldBe(error);
        producto.StockActual.ShouldBe(error is null ? 1 : 0);
    }

    [Fact]
    public void Registrar_ProductoRepetido_FallaSinTocarElStock()
    {
        var producto = Producto(1, 10_000m);

        var resultado = Compra.Registrar(Temu, Hoy, null, Money.Cero,
            [new LineaDeCompra(producto, 1, Money.De(1m)), new LineaDeCompra(producto, 2, Money.De(1m))], Ahora);

        resultado.Error!.ShouldContain("está dos veces");
        producto.StockActual.ShouldBe(0);
    }

    // El tope es de 999.999.999.999 pesos para cada línea y para el total con sus cargos.
    [Theory]
    [InlineData(999_999, 999_999_999_999, 0, 0, "El valor de \"Producto 1\" es demasiado grande. Revise la cantidad y el precio de compra.")]
    [InlineData(2, 500_000_000_000, 0, 0, "El valor de \"Producto 1\" es demasiado grande. Revise la cantidad y el precio de compra.")]
    [InlineData(1, 600_000_000_000, 400_000_000_000, 0, "El total de la compra es demasiado grande. Revise las cantidades, los precios y los cargos.")]
    [InlineData(1, 999_999_999_999, 0, 1, "El total de la compra es demasiado grande. Revise las cantidades, los precios y los cargos.")]
    [InlineData(1, 600_000_000_000, 399_999_999_998, 1, null)]
    public void Registrar_ConValoresEnormes_SoloHastaElTope(
        int cantidad, decimal costo, decimal costoDelOtro, decimal cargos, string? error)
    {
        var producto = Producto(1, 0m);

        var resultado = Compra.Registrar(Temu, Hoy, null, Money.De(cargos),
            [new LineaDeCompra(producto, cantidad, Money.De(costo)), new LineaDeCompra(Producto(2, 0m), 1, Money.De(costoDelOtro))], Ahora);

        resultado.Error.ShouldBe(error);
        producto.StockActual.ShouldBe(error is null ? cantidad : 0);
    }

    [Theory]
    [InlineData(0, 1_000, 0, "cantidad")]
    [InlineData(2, -1, 0, "precio de compra")]
    [InlineData(2, 1_000, -1, "cargos")]
    public void Registrar_ValoresInvalidos_Falla(int cantidad, decimal costo, decimal cargos, string mensaje)
    {
        var resultado = Compra.Registrar(Temu, Hoy, null, Money.De(cargos),
            [new LineaDeCompra(Producto(1, 1_000m), cantidad, Money.De(costo))], Ahora);

        resultado.Error!.ShouldContain(mensaje);
    }
}
