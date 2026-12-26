using System.Reflection;
using Ivranoq.Domain.Common;
using Ivranoq.Domain.Compras;
using Ivranoq.Domain.Inventario;
using Ivranoq.Domain.Productos;
using static Ivranoq.Domain.Tests.Compras.ComprasDePrueba;

namespace Ivranoq.Domain.Tests.Compras;

public sealed class AnularCompraTests
{
    [Fact]
    public void Anular_SacaElStockYDevuelveElCostoAnterior()
    {
        var producto = Producto(1, 2_000m, stock: 10);
        var compra = Registrar(0, new LineaDeCompra(producto, 10, Money.De(2_400m)));

        var movimientos = compra.Anular(" Pedido duplicado ", Diccionario(producto), SinCambios, Ahora.AddDays(1)).Valor;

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

        compra.Anular("Error", Diccionario(producto), SinCambios, Ahora);

        producto.Costo.ShouldBe(Money.De(7_000m));
        producto.StockActual.ShouldBe(2);
    }

    [Fact]
    public void Anular_SinStockPrevio_VuelveAlPrecioAnterior()
    {
        var producto = Producto(1, 14_900m);
        var compra = Registrar(0, new LineaDeCompra(producto, 4, Money.De(16_500m)));

        compra.Anular("Error", Diccionario(producto), SinCambios, Ahora);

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

        primera.Anular("Error", Diccionario(producto), ConCambio(producto), Ahora);

        producto.StockActual.ShouldBe(20);
        producto.Costo.ShouldBe(Money.De(2_300m));
    }

    [Fact]
    public void Anular_LaPrimeraDeDosIguales_SinStockPrevio_ConservaElCostoDeLaQueQueda()
    {
        var producto = Producto(1, 30_000m);
        var primera = Registrar(0, new LineaDeCompra(producto, 10, Money.De(42_000m)));
        Registrar(0, new LineaDeCompra(producto, 10, Money.De(42_000m)));

        primera.Anular("Repetida", Diccionario(producto), ConCambio(producto), Ahora);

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

        primera.Anular("Error", Diccionario(producto), ConCambio(producto), Ahora);

        producto.Costo.ShouldBe(Money.De(21_000m));
    }

    [Fact]
    public void Anular_LasDos_EmpezandoPorLaUltima_VuelveAlPrecioInicial()
    {
        var producto = Producto(1, 30_000m);
        var primera = Registrar(0, new LineaDeCompra(producto, 10, Money.De(42_000m)));
        var segunda = Registrar(0, new LineaDeCompra(producto, 10, Money.De(42_000m)));

        segunda.Anular("Error", Diccionario(producto), SinCambios, Ahora);
        producto.Costo.ShouldBe(Money.De(42_000m));
        primera.Anular("Error", Diccionario(producto), SinCambios, Ahora);

        producto.StockActual.ShouldBe(0);
        producto.Costo.ShouldBe(Money.De(30_000m));
    }

    [Fact]
    public void Anular_LasDos_EmpezandoPorLaPrimera_VuelveAlPrecioInicial()
    {
        // Al anular la primera, el promedio coincide con el que dejó la segunda, pero su precio anterior todavía la incluye.
        var producto = Producto(1, 20_000m, stock: 10);
        var primera = Registrar(0, new LineaDeCompra(producto, 10, Money.De(24_000m)));
        var segunda = Registrar(0, new LineaDeCompra(producto, 20, Money.De(26_000m)));

        primera.Anular("Error", Diccionario(producto), ConCambio(producto), Ahora);
        producto.Costo.ShouldBe(Money.De(24_000m));
        segunda.Anular("Error", Diccionario(producto), ConCambio(producto), Ahora);

        producto.StockActual.ShouldBe(10);
        producto.Costo.ShouldBe(Money.De(20_000m));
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

        var resultado = compra.Anular("Error", Diccionario(libreta, termo), SinCambios, Ahora);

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

        var resultado = compra.Anular("Error", new Dictionary<Guid, Producto> { [compra.Lineas[0].PresentacionId] = camiseta }, SinCambios, Ahora);

        resultado.Error!.ShouldContain("entraron 5 y solo quedan 2");
    }

    [Fact]
    public void Anular_SinMotivo_Falla()
    {
        var producto = Producto(1, 2_000m);
        var compra = Registrar(0, new LineaDeCompra(producto, 1, Money.De(2_000m)));

        compra.Anular(" ", Diccionario(producto), SinCambios, Ahora).Error.ShouldBe("Escriba el motivo de la anulación.");
    }

    [Fact]
    public void Anular_DosVeces_Falla()
    {
        var producto = Producto(1, 2_000m);
        var compra = Registrar(0, new LineaDeCompra(producto, 1, Money.De(2_000m)));
        compra.Anular("Error", Diccionario(producto), SinCambios, Ahora);

        compra.Anular("Otra vez", Diccionario(producto), SinCambios, Ahora).Error.ShouldBe("La compra ya está anulada.");
    }

    // El dominio todavía no tiene cómo agregarla.
    private static void AgregarPresentacion(Producto producto)
    {
        var otra = (Presentacion)Activator.CreateInstance(
            typeof(Presentacion), BindingFlags.Instance | BindingFlags.NonPublic, null, [producto.Id], null)!;
        var presentaciones = typeof(Producto).GetField("_presentaciones", BindingFlags.Instance | BindingFlags.NonPublic)!;
        ((List<Presentacion>)presentaciones.GetValue(producto)!).Add(otra);
    }

    private static HashSet<Guid> SinCambios => [];

    private static HashSet<Guid> ConCambio(Producto producto) => [producto.PresentacionUnica.Id];

    private static Dictionary<Guid, Producto> Diccionario(params Producto[] productos) =>
        productos.ToDictionary(p => p.PresentacionUnica.Id);
}
