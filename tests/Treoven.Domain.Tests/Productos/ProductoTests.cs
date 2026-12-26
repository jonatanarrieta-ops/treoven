using Treoven.Domain.Common;
using Treoven.Domain.Inventario;
using Treoven.Domain.Productos;

namespace Treoven.Domain.Tests.Productos;

public sealed class ProductoTests
{
    private static readonly DateTime Fecha = new(2026, 12, 2, 10, 0, 0);

    private static DatosDeProducto Datos(
        string? nombre = "Libreta larga con pasta",
        decimal costo = 14_900m,
        decimal precio = 35_000m,
        string? codigo = null,
        int? stockMinimo = null) =>
        new(codigo, nombre, CategoriaId: Guid.CreateVersion7(), Money.De(costo), Money.De(precio), stockMinimo);

    [Fact]
    public void Crear_QuedaActivoSinStockYConNombreDeBusqueda()
    {
        var producto = Producto.Crear(Datos(nombre: "  Termo Acero Rosá "), Fecha).Valor;

        producto.Nombre.ShouldBe("Termo Acero Rosá");
        producto.NombreBusqueda.ShouldBe("termo acero rosa");
        producto.Activo.ShouldBeTrue();
        producto.StockActual.ShouldBe(0);
        producto.FechaCreacion.ShouldBe(Fecha);
    }

    [Fact]
    public void Actualizar_CambiaElPrecioRealConStock_QuedaEnElKardex()
    {
        var producto = Producto.Crear(Datos(costo: 10_000m), Fecha).Valor;
        producto.RegistrarStockInicial(4, Fecha);

        var ajuste = producto.Actualizar(Datos(costo: 12_000m), Fecha.AddDays(1)).Valor!;

        ajuste.ShouldSatisfyAllConditions(
            m => m.Tipo.ShouldBe(TipoMovimiento.AjusteDeCosto),
            m => m.Cantidad.ShouldBe(0),
            m => m.StockResultante.ShouldBe(4),
            m => m.CostoPromedioResultante.ShouldBe(Money.De(12_000m)),
            m => m.Fecha.ShouldBe(Fecha.AddDays(1)));
        producto.StockActual.ShouldBe(4);
    }

    [Fact]
    public void Actualizar_SinStockOConElMismoPrecioReal_NoDejaMovimiento()
    {
        var producto = Producto.Crear(Datos(costo: 10_000m), Fecha).Valor;
        producto.Actualizar(Datos(costo: 12_000m), Fecha).Valor.ShouldBeNull();

        producto.RegistrarStockInicial(4, Fecha);
        producto.Actualizar(Datos(nombre: "Otro nombre", costo: 12_000m), Fecha).Valor.ShouldBeNull();
    }

    [Fact]
    public void Movimientos_GuardanElPrecioRealPromedioQueQueda()
    {
        var producto = Producto.Crear(Datos(costo: 10_000m), Fecha).Valor;

        producto.RegistrarStockInicial(4, Fecha).Valor.CostoPromedioResultante.ShouldBe(Money.De(10_000m));
        producto.Ajustar(-1, "Producto dañado", Fecha).Valor.CostoPromedioResultante.ShouldBe(Money.De(10_000m));
    }

    [Fact]
    public void Crear_CodigoVacio_QuedaSinCodigo()
    {
        Producto.Crear(Datos(codigo: "   "), Fecha).Valor.Codigo.ShouldBeNull();
        Producto.Crear(Datos(codigo: " LIB-01 "), Fecha).Valor.Codigo.ShouldBe("LIB-01");
    }

    [Theory]
    [InlineData(null, "Escriba el nombre del producto.")]
    [InlineData("  ", "Escriba el nombre del producto.")]
    public void Crear_SinNombre_Falla(string? nombre, string mensaje)
    {
        Producto.Crear(Datos(nombre: nombre), Fecha).Error.ShouldBe(mensaje);
    }

    [Theory]
    [InlineData(-1, 35_000)]
    [InlineData(14_900, -1)]
    public void Crear_PreciosNegativos_Falla(decimal costo, decimal precio)
    {
        Producto.Crear(Datos(costo: costo, precio: precio), Fecha).Error!.ShouldContain("negativos");
    }

    [Theory]
    [InlineData(1_000_000_000_000, 35_000, "El precio real es demasiado grande. Revíselo.")]
    [InlineData(14_900, 1_000_000_000_000, "El precio de venta es demasiado grande. Revíselo.")]
    [InlineData(999_999_999_999, 999_999_999_999, null)]
    public void Crear_ConPreciosEnormes_SoloHastaElTope(decimal costo, decimal precio, string? error) =>
        Producto.Crear(Datos(costo: costo, precio: precio), Fecha).Error.ShouldBe(error);

    [Fact]
    public void Crear_TextosDemasiadoLargos_Falla()
    {
        Producto.Crear(Datos(nombre: new string('a', 121)), Fecha).EsExitoso.ShouldBeFalse();
        Producto.Crear(Datos(codigo: new string('A', 31)), Fecha).EsExitoso.ShouldBeFalse();
    }

    [Fact]
    public void Crear_StockMinimoNegativo_Falla()
    {
        Producto.Crear(Datos(stockMinimo: -1), Fecha).Error.ShouldBe("El stock mínimo no puede ser negativo.");
    }

    [Fact]
    public void Actualizar_Invalido_NoCambiaNada()
    {
        var producto = Producto.Crear(Datos(), Fecha).Valor;

        producto.Actualizar(Datos(nombre: "Otro", precio: -5), Fecha.AddDays(1)).EsExitoso.ShouldBeFalse();

        producto.Nombre.ShouldBe("Libreta larga con pasta");
        producto.FechaModificacion.ShouldBe(Fecha);
    }

    [Fact]
    public void RegistrarStockInicial_SubeElStockYCreaElMovimiento()
    {
        var producto = Producto.Crear(Datos(), Fecha).Valor;

        var movimiento = producto.RegistrarStockInicial(9, Fecha).Valor;

        producto.StockActual.ShouldBe(9);
        movimiento.Tipo.ShouldBe(TipoMovimiento.StockInicial);
        movimiento.Cantidad.ShouldBe(9);
        movimiento.StockResultante.ShouldBe(9);
        movimiento.CostoUnitario.ShouldBe(Money.De(14_900m));
        movimiento.Presentacion.ShouldBeSameAs(producto.PresentacionUnica);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void RegistrarStockInicial_CantidadNoPositiva_Falla(int cantidad)
    {
        var producto = Producto.Crear(Datos(), Fecha).Valor;

        producto.RegistrarStockInicial(cantidad, Fecha).EsExitoso.ShouldBeFalse();
        producto.StockActual.ShouldBe(0);
    }

    [Fact]
    public void RegistrarStockInicial_DosVeces_Falla()
    {
        var producto = Producto.Crear(Datos(), Fecha).Valor;
        producto.RegistrarStockInicial(5, Fecha);

        producto.RegistrarStockInicial(3, Fecha).Error.ShouldBe("El producto ya tiene stock registrado.");
        producto.StockActual.ShouldBe(5);
    }

    [Theory]
    [InlineData(35_000, 14_900, true)]
    [InlineData(35_000, 35_000, false)]
    [InlineData(35_000, 60_000, false)]
    public void PrecioMenorQueCosto_SeDetecta(int costo, int precio, bool esperado) =>
        Producto.EsPrecioMenorQueCosto(Money.De(costo), Money.De(precio)).ShouldBe(esperado);

    [Theory]
    [InlineData(2, 3, true)]
    [InlineData(3, 3, true)]
    [InlineData(4, 3, false)]
    public void StockBajo_CuandoLlegaAlMinimo(int stock, int minimo, bool esperado)
    {
        var producto = Producto.Crear(Datos(stockMinimo: minimo), Fecha).Valor;
        producto.RegistrarStockInicial(stock, Fecha);

        producto.StockBajo.ShouldBe(esperado);
    }

    [Fact]
    public void StockBajo_SinMinimo_NuncaAvisa()
    {
        Producto.Crear(Datos(stockMinimo: null), Fecha).Valor.StockBajo.ShouldBeFalse();
    }

    [Fact]
    public void DesactivarYActivar_CambianElEstado()
    {
        var producto = Producto.Crear(Datos(), Fecha).Valor;

        producto.Desactivar();
        producto.Activo.ShouldBeFalse();
        producto.Activar();
        producto.Activo.ShouldBeTrue();
    }
}
