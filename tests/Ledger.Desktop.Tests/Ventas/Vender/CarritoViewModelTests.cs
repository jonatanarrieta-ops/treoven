using System.Globalization;
using Ledger.Application.Ventas;
using Ledger.Desktop.Ventas.Vender;

namespace Ledger.Desktop.Tests.Ventas.Vender;

public sealed class CarritoViewModelTests
{
    private readonly CarritoViewModel _carrito = new();

    public CarritoViewModelTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");

    private LineaEnVenta Agregar(ProductoEnVitrina producto, int veces = 1)
    {
        for (int i = 0; i < veces; i++)
        {
            _carrito.Agregar(producto).EsExitoso.ShouldBeTrue();
        }

        return _carrito.Lineas.Single(l => l.Producto.Producto.Id == producto.Producto.Id);
    }

    [Theory]
    [InlineData(0, null, "Agotado")]
    [InlineData(0, 2, "Agotado")]
    [InlineData(1, 2, "Queda 1")]
    [InlineData(2, 2, "Quedan 2")]
    [InlineData(3, 2, null)]
    [InlineData(1, null, null)]
    public void AvisoDeStock_SoloCuandoQuedaPoco(int stock, int? minimo, string? aviso)
    {
        var producto = EnVitrina.Crear(stock: stock, minimo: minimo);

        producto.AvisoDeStock.ShouldBe(aviso);
        producto.Agotado.ShouldBe(stock == 0);
    }

    [Fact]
    public void Agregar_DosVeces_SumaEnLaMismaLinea()
    {
        var linea = Agregar(EnVitrina.Crear(), veces: 2);

        _carrito.Lineas.Count.ShouldBe(1);
        linea.Cantidad.ShouldBe(2);
        linea.Precio.ShouldBe(48_000m);
        _carrito.Total.ShouldBe(96_000m);
    }

    [Fact]
    public void Agregar_DeNuevo_ConservaElPrecioEscrito()
    {
        var producto = EnVitrina.Crear();
        Agregar(producto).TextoPrecio = "45.000";

        Agregar(producto).TextoPrecio.ShouldBe("45.000");
        _carrito.Total.ShouldBe(90_000m);
    }

    [Fact]
    public void Agregar_MasQueElStock_FallaYNoCambia()
    {
        var producto = EnVitrina.Crear(stock: 2);
        var linea = Agregar(producto, veces: 2);

        var resultado = _carrito.Agregar(producto);

        resultado.Error.ShouldBe("No hay suficiente stock de \"Libreta larga\": hay 2 y en la venta ya van 2.");
        linea.Cantidad.ShouldBe(2);
    }

    [Fact]
    public void Agregar_UnAgotado_FallaYNoCreaLinea()
    {
        _carrito.Agregar(EnVitrina.Crear(stock: 0)).Error.ShouldBe("\"Libreta larga\" está agotado.");

        _carrito.Lineas.ShouldBeEmpty();
    }

    [Fact]
    public void Sumar_EnElLimiteDelStock_NoPasa()
    {
        var linea = Agregar(EnVitrina.Crear(stock: 2));

        _carrito.SumarCommand.Execute(linea);
        linea.PuedeSumar.ShouldBeFalse();
        _carrito.SumarCommand.Execute(linea);

        linea.Cantidad.ShouldBe(2);
    }

    [Fact]
    public void Restar_ConUnaUnidad_NoBajaDeUno()
    {
        var linea = Agregar(EnVitrina.Crear(), veces: 2);

        _carrito.RestarCommand.Execute(linea);
        _carrito.RestarCommand.Execute(linea);

        linea.Cantidad.ShouldBe(1);
        _carrito.Lineas.ShouldHaveSingleItem();
    }

    [Fact]
    public void Quitar_SacaSoloEsaLinea()
    {
        var linea = Agregar(EnVitrina.Crear());
        Agregar(EnVitrina.Crear("Termo", 18_000m));

        _carrito.QuitarCommand.Execute(linea);

        _carrito.Lineas.Single().Producto.Producto.Nombre.ShouldBe("Termo");
        _carrito.Total.ShouldBe(18_000m);
    }

    [Fact]
    public void Vaciar_DejaElTotalEnCero()
    {
        Agregar(EnVitrina.Crear());

        _carrito.VaciarCommand.Execute(null);

        _carrito.Lineas.ShouldBeEmpty();
        _carrito.Total.ShouldBe(0m);
    }

    [Fact]
    public void EscribirPrecio_CambiaElTotalAlInstante()
    {
        var linea = Agregar(EnVitrina.Crear(), veces: 2);
        decimal avisado = 0m;
        _carrito.Cambio += (_, _) => avisado = _carrito.Total;

        linea.TextoPrecio = "45.000";

        avisado.ShouldBe(90_000m);
    }

    [Fact]
    public void EscribirPrecioVacio_UsaElDeLista()
    {
        var linea = Agregar(EnVitrina.Crear());

        linea.TextoPrecio = "";

        linea.Error.ShouldBeNull();
        _carrito.LineasParaCobrar().Valor.Single().PrecioUnitario.ShouldBe(48_000m);
    }

    // El total de la pantalla tiene que ser el que queda guardado, que va en centavos.
    [Fact]
    public void EscribirPrecio_ConMasDeDosDecimales_SeRedondeaComoAlGuardar()
    {
        var linea = Agregar(EnVitrina.Crear(), veces: 3);

        linea.TextoPrecio = "10,005";

        linea.Precio.ShouldBe(10.01m);
        _carrito.Total.ShouldBe(30.03m);
    }

    [Fact]
    public void EscribirPrecioPorDebajoDelReal_AvisaSinImpedir()
    {
        var linea = Agregar(EnVitrina.Crear());

        linea.TextoPrecio = "10.000";

        linea.Advertencia.ShouldBe("Por debajo de su precio real ($ 14.900).");
        linea.Error.ShouldBeNull();
        _carrito.LineasParaCobrar().EsExitoso.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("1,5")]
    [InlineData("abc")]
    [InlineData("99999999999")]
    public void LineasParaCobrar_ConTextoInvalido_FallaConElNombreDelProducto(string cantidad)
    {
        Agregar(EnVitrina.Crear("Termo"));
        Agregar(EnVitrina.Crear()).TextoCantidad = cantidad;

        _carrito.LineasParaCobrar().Error
            .ShouldBe("\"Libreta larga\": la cantidad debe ser un número entero mayor que cero.");
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("-5")]
    [InlineData("79228162514264337593543950335")]
    public void LineasParaCobrar_ConPrecioInvalido_Falla(string precio)
    {
        Agregar(EnVitrina.Crear(), veces: 2).TextoPrecio = precio;

        _carrito.LineasParaCobrar().Error!.ShouldStartWith("\"Libreta larga\": escriba el precio");
        _carrito.Total.ShouldBe(0m);
    }

    [Fact]
    public void LineasParaCobrar_ConMasQueElStock_Falla()
    {
        Agregar(EnVitrina.Crear(stock: 3)).TextoCantidad = "4";

        _carrito.LineasParaCobrar().Error.ShouldBe("\"Libreta larga\": solo hay 3.");
    }

    [Fact]
    public void LineasParaCobrar_LlevaLoQueSeVe()
    {
        var producto = EnVitrina.Crear();
        var linea = Agregar(producto);
        linea.TextoCantidad = "3";
        linea.TextoPrecio = "$ 45.000";

        _carrito.LineasParaCobrar().Valor.ShouldBe([new LineaVentaNueva(producto.Producto.Id, 3, 45_000m)]);
        _carrito.Total.ShouldBe(135_000m);
    }

    [Fact]
    public void ActualizarProductos_ConservaLoEscritoYUsaElStockNuevo()
    {
        var producto = EnVitrina.Crear();
        var linea = Agregar(producto, veces: 3);
        linea.TextoPrecio = "45.000";

        _carrito.ActualizarProductos([ConOtrosDatos(producto, stock: 2, precio: 50_000m)]);

        linea.TextoPrecio.ShouldBe("45.000");
        linea.TextoCantidad.ShouldBe("3");
        linea.Error.ShouldBe("Solo hay 2.");

        _carrito.RestarCommand.Execute(linea);
        linea.Error.ShouldBeNull();
    }

    [Fact]
    public void ActualizarProductos_SinPrecioEscrito_TomaElPrecioDeListaNuevo()
    {
        var producto = EnVitrina.Crear();
        var linea = Agregar(producto);

        _carrito.ActualizarProductos([ConOtrosDatos(producto, stock: 3, precio: 50_000m)]);

        linea.TextoPrecio.ShouldBe("50.000");
        _carrito.Total.ShouldBe(50_000m);
    }

    [Fact]
    public void ActualizarProductos_ProductoAgotado_MarcaLaLinea()
    {
        var producto = EnVitrina.Crear();
        var linea = Agregar(producto);

        _carrito.ActualizarProductos([ConOtrosDatos(producto, stock: 0, precio: 48_000m)]);

        linea.Error.ShouldBe("Se agotó.");
        _carrito.LineasParaCobrar().Error.ShouldBe("\"Libreta larga\": se agotó.");
    }

    [Fact]
    public void ActualizarProductos_ProductoQueYaNoEsta_MarcaLaLinea()
    {
        var producto = EnVitrina.Crear();
        var linea = Agregar(producto);

        _carrito.ActualizarProductos([]);

        linea.Error.ShouldBe("Ya no está disponible.");
        _carrito.LineasParaCobrar().EsExitoso.ShouldBeFalse();

        _carrito.ActualizarProductos([producto]);
        linea.Error.ShouldBeNull();
    }

    private static ProductoEnVitrina ConOtrosDatos(ProductoEnVitrina producto, int stock, decimal precio) =>
        producto with { Producto = producto.Producto with { StockActual = stock, PrecioVenta = precio } };
}
