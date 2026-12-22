using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Ledger.Domain.Ventas;

namespace Ledger.Domain.Tests.Ventas;

public sealed class VentaTests
{
    private static readonly Guid TiendaFisica = Guid.CreateVersion7();
    private static readonly FormaDePago Efectivo = new(Guid.CreateVersion7(), EnEfectivo: true);
    private static readonly DateTime Ahora = new(2026, 12, 3, 10, 0, 0);
    private readonly Cliente _laura = Cliente.Crear("Laura", "3001234567", Ahora).Valor;

    private static Producto Producto(int numero, decimal costo, decimal precio, int stock)
    {
        var producto = Domain.Productos.Producto.Crear(
            new DatosDeProducto(null, $"Producto {numero}", null, Money.De(costo), Money.De(precio), null), Ahora).Valor;
        producto.RegistrarStockInicial(stock, Ahora);
        return producto;
    }

    private static DatosDeVenta Contado(params LineaDeVenta[] lineas) =>
        new(null, TiendaFisica, CondicionDePago.Contado, null, Efectivo, Money.Cero, lineas);

    private DatosDeVenta Credito(decimal abono, params LineaDeVenta[] lineas) =>
        new(_laura, TiendaFisica, CondicionDePago.Credito, null, Efectivo, Money.De(abono), lineas);

    private static LineaDeVenta Linea(Producto producto, int cantidad, decimal precio) =>
        new(producto, cantidad, Money.De(precio));

    [Fact]
    public void Registrar_ACreditoConFechaAcordada_LaGuarda()
    {
        var fecha = new DateOnly(2026, 12, 20);
        var datos = Credito(0m, Linea(Producto(1, 1_000m, 2_000m, stock: 2), 1, 2_000m)) with { FechaAcordada = fecha };

        Venta.Registrar(datos, Ahora).Valor.Venta.FechaAcordada.ShouldBe(fecha);
    }

    [Fact]
    public void Registrar_ConFechaAcordadaHoy_LaAcepta()
    {
        var hoy = DateOnly.FromDateTime(Ahora);
        var datos = Credito(0m, Linea(Producto(1, 1_000m, 2_000m, stock: 2), 1, 2_000m)) with { FechaAcordada = hoy };

        Venta.Registrar(datos, Ahora).Valor.Venta.FechaAcordada.ShouldBe(hoy);
    }

    [Fact]
    public void Registrar_ConFechaAcordadaPasada_Falla()
    {
        var producto = Producto(1, 1_000m, 2_000m, stock: 2);
        var datos = Credito(0m, Linea(producto, 1, 2_000m)) with { FechaAcordada = DateOnly.FromDateTime(Ahora).AddDays(-1) };

        Venta.Registrar(datos, Ahora).Error.ShouldBe("La fecha acordada no puede ser anterior a hoy.");
        producto.StockActual.ShouldBe(2);
    }

    [Fact]
    public void Registrar_DeContado_IgnoraLaFechaAcordada()
    {
        var datos = Contado(Linea(Producto(1, 1_000m, 2_000m, stock: 2), 1, 2_000m))
            with { FechaAcordada = DateOnly.FromDateTime(Ahora).AddDays(-1) };

        Venta.Registrar(datos, Ahora).Valor.Venta.FechaAcordada.ShouldBeNull();
    }

    // El mismo tope de una compra: 999.999.999.999 pesos para cada línea y para el total.
    [Theory]
    [InlineData(999_999, 999_999_999_999, 0, "El valor de \"Producto 1\" es demasiado grande. Revise la cantidad y el precio de venta.")]
    [InlineData(2, 500_000_000_000, 0, "El valor de \"Producto 1\" es demasiado grande. Revise la cantidad y el precio de venta.")]
    [InlineData(1, 600_000_000_000, 400_000_000_000, "El total de la venta es demasiado grande. Revise las cantidades y los precios.")]
    [InlineData(1, 600_000_000_000, 399_999_999_999, null)]
    public void Registrar_ConValoresEnormes_SoloHastaElTope(int cantidad, decimal precio, decimal precioDelOtro, string? error)
    {
        var producto = Producto(1, 0m, 0m, stock: 999_999);

        var resultado = Venta.Registrar(
            Contado(Linea(producto, cantidad, precio), Linea(Producto(2, 0m, 0m, stock: 1), 1, precioDelOtro)), Ahora);

        resultado.Error.ShouldBe(error);
        producto.StockActual.ShouldBe(error is null ? 999_999 - cantidad : 999_999);
    }

    [Fact]
    public void Numero_SeAsignaUnaSolaVezYDebeSerPositivo()
    {
        var venta = Venta.Registrar(Contado(Linea(Producto(1, 1_000m, 2_000m, stock: 2), 1, 2_000m)), Ahora).Valor.Venta;

        venta.Numero.ShouldBe(0);
        Should.Throw<ArgumentOutOfRangeException>(() => venta.AsignarNumero(0));
        venta.AsignarNumero(7);
        venta.Numero.ShouldBe(7);
        Should.Throw<InvalidOperationException>(() => venta.AsignarNumero(8));
        venta.Numero.ShouldBe(7);
    }

    // Así se distingue el pago hecho al vender de los abonos que llegan después.
    [Fact]
    public void Registrar_SuPagoQuedaRegistradoEnElMomentoDeLaVenta()
    {
        var libreta = Producto(1, 15_000m, 48_000m, stock: 5);

        var contado = Venta.Registrar(Contado(Linea(libreta, 1, 48_000m)), Ahora).Valor.Venta;
        var credito = Venta.Registrar(Credito(10_000m, Linea(libreta, 1, 48_000m)), Ahora).Valor.Venta;

        contado.Pagos.Single().Registrado.ShouldBe(contado.Fecha);
        credito.Pagos.Single().Registrado.ShouldBe(credito.Fecha);
    }

    [Fact]
    public void Contado_DescuentaStockGuardaCostoYQuedaPagada()
    {
        var libreta = Producto(1, 15_000m, 48_000m, stock: 5);
        var termo = Producto(2, 7_000m, 18_000m, stock: 3);

        var (venta, movimientos) = Venta.Registrar(
            Contado(Linea(libreta, 2, 45_000m), Linea(termo, 1, 18_000m)), Ahora).Valor;

        venta.TotalBruto.ShouldBe(Money.De(108_000m));
        venta.Saldo.ShouldBe(Money.Cero);
        venta.Pagos.Single().Monto.ShouldBe(Money.De(108_000m));
        venta.Pagos.Single().MetodoPagoId.ShouldBe(Efectivo.MetodoPagoId);
        libreta.StockActual.ShouldBe(3);
        termo.StockActual.ShouldBe(2);
        var linea = venta.Lineas[0];
        linea.NombreProducto.ShouldBe("Producto 1");
        linea.PrecioUnitario.ShouldBe(Money.De(45_000m));
        linea.CostoUnitario.ShouldBe(Money.De(15_000m));
        movimientos.Select(m => (m.Tipo, m.Cantidad, m.CostoUnitario)).ShouldBe(
        [
            (TipoMovimiento.SalidaVenta, -2, Money.De(15_000m)),
            (TipoMovimiento.SalidaVenta, -1, Money.De(7_000m)),
        ]);
        movimientos.ShouldAllBe(m => m.Venta == venta);
    }

    [Fact]
    public void ConComision_CalculaComisionYNetoSinCambiarLoQuePagaElCliente()
    {
        var libreta = Producto(1, 15_000m, 48_000m, stock: 5);
        var datos = Contado(Linea(libreta, 1, 48_000m)) with { Comision = Percentage.De(7.5m) };

        var venta = Venta.Registrar(datos, Ahora).Valor.Venta;

        venta.PorcentajeComision.ShouldBe(Percentage.De(7.5m));
        venta.Comision.ShouldBe(Money.De(3_600m));
        venta.Neto.ShouldBe(Money.De(44_400m));
        venta.Pagos.Single().Monto.ShouldBe(Money.De(48_000m));
    }

    [Fact]
    public void SinComision_ComisionCero()
    {
        var venta = Venta.Registrar(Contado(Linea(Producto(1, 1_000m, 2_000m, 1), 1, 2_000m)), Ahora).Valor.Venta;

        venta.PorcentajeComision.ShouldBe(Percentage.Cero);
        venta.Comision.ShouldBe(Money.Cero);
        venta.Neto.ShouldBe(venta.TotalBruto);
    }

    [Fact]
    public void CreditoConAbono_ElSaldoEsBrutoMenosAbono()
    {
        // Con comisión el cliente sigue debiendo el bruto.
        var libreta = Producto(1, 15_000m, 28_000m, stock: 5);
        var datos = Credito(1_600m, Linea(libreta, 1, 28_000m)) with { Comision = Percentage.De(10m) };

        var venta = Venta.Registrar(datos, Ahora).Valor.Venta;

        venta.Condicion.ShouldBe(CondicionDePago.Credito);
        venta.Saldo.ShouldBe(Money.De(26_400m));
        venta.Pagos.Single().Monto.ShouldBe(Money.De(1_600m));
        venta.Cliente.ShouldBeSameAs(_laura);
    }

    [Fact]
    public void CreditoSinAbono_NoCreaPagosNiPideMetodo()
    {
        var libreta = Producto(1, 15_000m, 28_000m, stock: 5);
        var datos = Credito(0m, Linea(libreta, 1, 28_000m)) with { FormaDePago = null };

        var venta = Venta.Registrar(datos, Ahora).Valor.Venta;

        venta.Pagos.ShouldBeEmpty();
        venta.Saldo.ShouldBe(Money.De(28_000m));
    }

    [Fact]
    public void CreditoConAbonoTotal_QuedaPagada()
    {
        var libreta = Producto(1, 15_000m, 28_000m, stock: 5);

        var venta = Venta.Registrar(Credito(28_000m, Linea(libreta, 1, 28_000m)), Ahora).Valor.Venta;

        venta.Saldo.ShouldBe(Money.Cero);
    }

    [Fact]
    public void PrecioCero_SePermiteYNoCreaPago()
    {
        var libreta = Producto(1, 15_000m, 28_000m, stock: 5);

        var venta = Venta.Registrar(Contado(Linea(libreta, 1, 0m)) with { FormaDePago = null }, Ahora).Valor.Venta;

        venta.TotalBruto.ShouldBe(Money.Cero);
        venta.Pagos.ShouldBeEmpty();
    }

    [Fact]
    public void StockInsuficiente_FallaSinTocarElStock()
    {
        var libreta = Producto(1, 15_000m, 28_000m, stock: 2);
        var termo = Producto(2, 7_000m, 18_000m, stock: 5);

        var resultado = Venta.Registrar(Contado(Linea(termo, 1, 18_000m), Linea(libreta, 3, 28_000m)), Ahora);

        resultado.Error.ShouldBe("No hay suficiente stock de \"Producto 1\": hay 2 y se quieren vender 3.");
        libreta.StockActual.ShouldBe(2);
        termo.StockActual.ShouldBe(5);
    }

    [Fact]
    public void ProductoInactivo_NoSeVende()
    {
        var libreta = Producto(1, 15_000m, 28_000m, stock: 2);
        libreta.Desactivar();

        Venta.Registrar(Contado(Linea(libreta, 1, 28_000m)), Ahora).Error
            .ShouldBe("\"Producto 1\" está inactivo y no se puede vender.");
    }

    [Fact]
    public void Validaciones()
    {
        var libreta = Producto(1, 15_000m, 28_000m, stock: 5);

        Venta.Registrar(Contado(), Ahora).Error.ShouldBe("Agregue al menos un producto a la venta.");
        Venta.Registrar(Contado(Linea(libreta, 0, 1m)), Ahora).Error
            .ShouldBe("La cantidad de cada producto debe ser mayor que cero.");
        Venta.Registrar(Contado(Linea(libreta, 1, -1m)), Ahora).Error.ShouldBe("El precio de venta no puede ser negativo.");
        Venta.Registrar(Contado(Linea(libreta, 1, 1m), Linea(libreta, 1, 1m)), Ahora).Error!.ShouldContain("está dos veces");
        Venta.Registrar(Contado(Linea(libreta, 1, 1m)) with { FormaDePago = null }, Ahora).Error
            .ShouldBe("Elija el método de pago.");
        Venta.Registrar(Credito(0m, Linea(libreta, 1, 1m)) with { Cliente = null }, Ahora).Error
            .ShouldBe("Una venta a crédito necesita el cliente: escriba su nombre.");
        Venta.Registrar(Credito(2m, Linea(libreta, 1, 1m)), Ahora).Error
            .ShouldBe("El abono no puede ser mayor que el total de la venta.");
        Venta.Registrar(Credito(-1m, Linea(libreta, 1, 1m)), Ahora).Error.ShouldBe("El abono no puede ser negativo.");
        libreta.StockActual.ShouldBe(5);
    }

    [Fact]
    public void Cliente_ValidaNombreYNormalizaBusqueda()
    {
        Cliente.Crear("  ", null, Ahora).Error.ShouldBe("Escriba el nombre del cliente.");

        var cliente = Cliente.Crear(" María José ", "  ", Ahora).Valor;

        cliente.Nombre.ShouldBe("María José");
        cliente.NombreBusqueda.ShouldBe("maria jose");
        cliente.Contacto.ShouldBeNull();
    }
}
