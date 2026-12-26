using System.Globalization;
using Treoven.Application.Productos;
using Treoven.Desktop.Compras;
using Treoven.Desktop.Tests.Compras;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Tests.Ventas.Lista;
using Treoven.Desktop.Tests.Ventas.Vender;
using Treoven.Desktop.Ventas.Vender;
using ImagenesFalsas = Treoven.Desktop.Tests.Ventas.Vender.ImagenesFalsas;
using VentasFalsas = Treoven.Desktop.Tests.Ventas.Vender.VentasFalsas;

namespace Treoven.Desktop.Tests.Common;

public sealed class BusquedaDeProductosTests
{
    private readonly ProductosFalsos _productos = new();
    private readonly NuevaCompraViewModel _compra;
    private readonly VenderViewModel _vender;

    public BusquedaDeProductosTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        var reloj = new RelojFijo(new DateTimeOffset(ComprasDePrueba.Ahora, TimeSpan.FromHours(-5)));
        _compra = new NuevaCompraViewModel(new ComprasFalsas(), _productos, new ImagenesFalsas(), reloj);
        _vender = new VenderViewModel(
            new VentasFalsas(), _productos, new ImagenesFalsas(), new VentanasDeCajaFalsas(),
            new RecibosFalsos().ViewModel(), new RegistroFalso<VenderViewModel>());
        _productos.Todos.Clear();
    }

    // El código completo; después los que empiezan así, los que tienen una palabra que empieza así y los demás.
    [Theory]
    [InlineData("ca", "Calzón, Camiseta, Bermuda (caqui), Tenis de caña, Bermuda deportiva secado rápido, Vaca de peluche")]
    [InlineData("CÁ", "Calzón, Camiseta, Bermuda (caqui), Tenis de caña, Bermuda deportiva secado rápido, Vaca de peluche")]
    [InlineData("vac-1", "Vaca de peluche")]
    [InlineData("b-1", "Camiseta, Bermuda deportiva secado rápido")]
    public async Task Resultados_DelMasParecidoAlMenos(string texto, string esperados)
    {
        Agregar("Bermuda deportiva secado rápido", "AB-12");
        Agregar("Vaca de peluche", "VAC-1");
        Agregar("Tenis de caña");
        Agregar("Camiseta", "B-1");
        Agregar("Bermuda (caqui)");
        Agregar("Calzón");
        Agregar("Gorra");
        await _compra.CargarAsync();
        await _vender.CargarAsync();

        (_compra.Texto, _vender.Texto) = (texto, texto);

        string.Join(", ", _compra.Resultados.Select(r => r.Producto.Nombre)).ShouldBe(esperados);
        string.Join(", ", _vender.Productos.Select(r => r.Producto.Nombre)).ShouldBe(esperados);
    }

    [Theory]
    [InlineData("ninos-1")]
    [InlineData("NIÑOS")]
    public async Task ElCodigo_SeBuscaSinTildesNiMayusculas(string texto)
    {
        Agregar("Camiseta", "Niños-1");
        await _compra.CargarAsync();

        _compra.Texto = texto;

        _compra.Resultados.ShouldHaveSingleItem();
    }

    [Theory]
    [InlineData(0, "0 disponibles")]
    [InlineData(1, "1 disponible")]
    [InlineData(5, "5 disponibles")]
    public void Vender_DiceCuantosHay(int stock, string esperado) =>
        EnVitrina.Crear(stock: stock).Descripcion.ShouldBe($"Libreta larga, $ 48.000, {esperado}");

    private void Agregar(string nombre, string? codigo = null) =>
        _productos.Todos.Add(new ProductoResumen(Guid.CreateVersion7(), codigo, nombre, null, 10_000m, 40_000m, 5, null, null, true));
}
