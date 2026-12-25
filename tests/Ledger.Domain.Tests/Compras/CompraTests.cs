using System.Globalization;
using System.Reflection;
using Ledger.Domain.Common;
using Ledger.Domain.Compras;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;

namespace Ledger.Domain.Tests.Compras;

public sealed class CompraTests
{
    private static readonly DateTime Ahora = new(2026, 12, 3, 10, 0, 0);
    private static readonly DateOnly Hoy = DateOnly.FromDateTime(Ahora);
    private readonly Proveedor _temu = Proveedor.Crear("Temu", null).Valor;

    private static Producto Producto(int numero, decimal costo, int stock = 0)
    {
        var producto = Domain.Productos.Producto.Crear(
            new DatosDeProducto(null, $"Producto {numero}", null, Money.De(costo), Money.De(costo * 2), null), Ahora).Valor;
        if (stock > 0)
        {
            producto.RegistrarStockInicial(stock, Ahora);
        }

        return producto;
    }

    private Compra Registrar(decimal cargos, params LineaDeCompra[] lineas) =>
        Compra.Registrar(_temu, Hoy, null, Money.De(cargos), lineas, Ahora).Valor.Compra;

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
            _temu, Hoy, "Pedido 123", Money.Cero, [new LineaDeCompra(producto, 10, Money.De(2_400m))], Ahora).Valor;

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
        Compra.Registrar(_temu, Hoy, null, Money.Cero, [], Ahora).Error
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
            _temu, DateOnly.Parse(fecha, CultureInfo.InvariantCulture), null, Money.Cero,
            [new LineaDeCompra(producto, 1, Money.De(1_000m))], Ahora);

        resultado.Error.ShouldBe(error);
        producto.StockActual.ShouldBe(error is null ? 1 : 0);
    }

    [Fact]
    public void Registrar_ProductoRepetido_FallaSinTocarElStock()
    {
        var producto = Producto(1, 10_000m);

        var resultado = Compra.Registrar(_temu, Hoy, null, Money.Cero,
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

        var resultado = Compra.Registrar(_temu, Hoy, null, Money.De(cargos),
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
        var resultado = Compra.Registrar(_temu, Hoy, null, Money.De(cargos),
            [new LineaDeCompra(Producto(1, 1_000m), cantidad, Money.De(costo))], Ahora);

        resultado.Error!.ShouldContain(mensaje);
    }

    [Fact]
    public void Anular_SacaElStockYDevuelveElCostoAnterior()
    {
        var producto = Producto(1, 2_000m, stock: 10);
        var compra = Registrar(0, new LineaDeCompra(producto, 10, Money.De(2_400m)));

        var movimientos = compra.Anular(" Pedido duplicado ", Diccionario(producto), SinPosteriores, Ahora.AddDays(1)).Valor;

        producto.StockActual.ShouldBe(10);
        producto.Costo.ShouldBe(Money.De(2_000m));
        compra.Anulada.ShouldBeTrue();
        compra.MotivoAnulacion.ShouldBe("Pedido duplicado");
        var movimiento = movimientos.Single();
        movimiento.Tipo.ShouldBe(TipoMovimiento.ReversionAnulacionCompra);
        movimiento.Cantidad.ShouldBe(-10);
        movimiento.Motivo.ShouldBe("Compra anulada: Pedido duplicado");
    }

    [Fact]
    public void Anular_ConPromedioRedondeado_VuelveExactoAlPrecioAnterior()
    {
        // 2 a $7.000 + 5 a $8.800 = promedio $8.285,71 (redondeado). Al anular debe volver a $7.000 exactos.
        var producto = Producto(1, 7_000m, stock: 2);
        var compra = Registrar(0, new LineaDeCompra(producto, 5, Money.De(8_800m)));
        producto.Costo.ShouldBe(Money.De(8_285.71m));

        compra.Anular("Error", Diccionario(producto), SinPosteriores, Ahora);

        producto.Costo.ShouldBe(Money.De(7_000m));
        producto.StockActual.ShouldBe(2);
    }

    [Fact]
    public void Anular_SinStockPrevio_VuelveAlPrecioAnterior()
    {
        var producto = Producto(1, 14_900m);
        var compra = Registrar(0, new LineaDeCompra(producto, 4, Money.De(16_500m)));

        compra.Anular("Error", Diccionario(producto), SinPosteriores, Ahora);

        producto.Costo.ShouldBe(Money.De(14_900m));
        producto.StockActual.ShouldBe(0);
    }

    [Fact]
    public void Anular_DespuesDeOtraCompra_DescuentaSoloLaAnulada()
    {
        // 10 a $2.000 + 10 a $2.400 (promedio $2.200) + 10 a $2.600 (promedio $2.333,33).
        // Al anular la de $2.400 quedan 20: (30 × 2.333,33 − 10 × 2.400) ÷ 20 = $2.300.
        var producto = Producto(1, 2_000m, stock: 10);
        var primera = Registrar(0, new LineaDeCompra(producto, 10, Money.De(2_400m)));
        Registrar(0, new LineaDeCompra(producto, 10, Money.De(2_600m)));

        primera.Anular("Error", Diccionario(producto), ConPosterior(producto), Ahora);

        producto.StockActual.ShouldBe(20);
        producto.Costo.ShouldBe(Money.De(2_300m));
    }

    [Fact]
    public void Anular_LaPrimeraDeDosIguales_SinStockPrevio_ConservaElCostoDeLaQueQueda()
    {
        var producto = Producto(1, 30_000m);
        var primera = Registrar(0, new LineaDeCompra(producto, 10, Money.De(42_000m)));
        Registrar(0, new LineaDeCompra(producto, 10, Money.De(42_000m)));

        primera.Anular("Repetida", Diccionario(producto), ConPosterior(producto), Ahora);

        producto.StockActual.ShouldBe(10);
        producto.Costo.ShouldBe(Money.De(42_000m));
    }

    [Fact]
    public void Anular_ConOtraCompraAlCostoPromedio_DescuentaSoloLaAnulada()
    {
        // 10 a $20.000 + 10 a $24.000 (promedio $22.000) + 10 a $22.000. Quedan 20: (30 × 22.000 − 10 × 24.000) ÷ 20 = $21.000.
        var producto = Producto(1, 20_000m, stock: 10);
        var primera = Registrar(0, new LineaDeCompra(producto, 10, Money.De(24_000m)));
        Registrar(0, new LineaDeCompra(producto, 10, Money.De(22_000m)));

        primera.Anular("Error", Diccionario(producto), ConPosterior(producto), Ahora);

        producto.Costo.ShouldBe(Money.De(21_000m));
    }

    [Fact]
    public void Anular_LasDos_EmpezandoPorLaUltima_VuelveAlPrecioInicial()
    {
        var producto = Producto(1, 30_000m);
        var primera = Registrar(0, new LineaDeCompra(producto, 10, Money.De(42_000m)));
        var segunda = Registrar(0, new LineaDeCompra(producto, 10, Money.De(42_000m)));

        segunda.Anular("Error", Diccionario(producto), SinPosteriores, Ahora);
        producto.Costo.ShouldBe(Money.De(42_000m));
        primera.Anular("Error", Diccionario(producto), SinPosteriores, Ahora);

        producto.StockActual.ShouldBe(0);
        producto.Costo.ShouldBe(Money.De(30_000m));
    }

    [Fact]
    public void Anular_SiYaSeVendioParte_FallaYNoCambiaNada()
    {
        var libreta = Producto(1, 2_000m);
        var termo = Producto(2, 2_000m);
        var compra = Registrar(0,
            new LineaDeCompra(libreta, 5, Money.De(2_000m)),
            new LineaDeCompra(termo, 3, Money.De(2_000m)));
        termo.Ajustar(-1, "Vendido sin sistema", Ahora);

        var resultado = compra.Anular("Error", Diccionario(libreta, termo), SinPosteriores, Ahora);

        resultado.Error!.ShouldContain("entraron 3 y solo quedan 2");
        libreta.StockActual.ShouldBe(5);
        compra.Anulada.ShouldBeFalse();
    }

    // Hoy ningún producto tiene dos presentaciones, pero el mensaje tiene que ser de la que se compró.
    [Fact]
    public void Anular_ConOtraPresentacion_DiceLasUnidadesDeLaQueSeCompro()
    {
        var camiseta = Producto(1, 2_000m);
        var compra = Registrar(0, new LineaDeCompra(camiseta, 5, Money.De(2_000m)));
        camiseta.Ajustar(-3, "Conteo", Ahora);
        AgregarPresentacion(camiseta);

        var resultado = compra.Anular("Error", new Dictionary<Guid, Producto> { [compra.Lineas[0].PresentacionId] = camiseta }, SinPosteriores, Ahora);

        resultado.Error!.ShouldContain("entraron 5 y solo quedan 2");
    }

    [Fact]
    public void Anular_SinMotivo_Falla()
    {
        var producto = Producto(1, 2_000m);
        var compra = Registrar(0, new LineaDeCompra(producto, 1, Money.De(2_000m)));

        compra.Anular(" ", Diccionario(producto), SinPosteriores, Ahora).Error.ShouldBe("Escriba el motivo de la anulación.");
    }

    [Fact]
    public void Anular_DosVeces_Falla()
    {
        var producto = Producto(1, 2_000m);
        var compra = Registrar(0, new LineaDeCompra(producto, 1, Money.De(2_000m)));
        compra.Anular("Error", Diccionario(producto), SinPosteriores, Ahora);

        compra.Anular("Otra vez", Diccionario(producto), SinPosteriores, Ahora).Error.ShouldBe("La compra ya está anulada.");
    }

    [Fact]
    public void Proveedor_ContactoOpcional()
    {
        Proveedor.Crear(" Temu ", "  ").Valor.ShouldSatisfyAllConditions(
            p => p.Nombre.ShouldBe("Temu"),
            p => p.Contacto.ShouldBeNull());
        Proveedor.Crear(" ", null).Error.ShouldBe("Escriba el nombre del proveedor.");
    }

    // El dominio todavía no tiene cómo agregarla.
    private static void AgregarPresentacion(Producto producto)
    {
        var otra = (Presentacion)Activator.CreateInstance(
            typeof(Presentacion), BindingFlags.Instance | BindingFlags.NonPublic, null, [producto.Id], null)!;
        var presentaciones = typeof(Producto).GetField("_presentaciones", BindingFlags.Instance | BindingFlags.NonPublic)!;
        ((List<Presentacion>)presentaciones.GetValue(producto)!).Add(otra);
    }

    private static HashSet<Guid> SinPosteriores => [];

    private static HashSet<Guid> ConPosterior(Producto producto) => [producto.PresentacionUnica.Id];

    private static Dictionary<Guid, Producto> Diccionario(params Producto[] productos) =>
        productos.ToDictionary(p => p.PresentacionUnica.Id);
}
