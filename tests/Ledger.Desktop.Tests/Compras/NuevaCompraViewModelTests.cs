using System.Globalization;
using Ledger.Application.Compras;
using Ledger.Application.Productos;
using Ledger.Desktop.Compras;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Tests.Compras;

public sealed class NuevaCompraViewModelTests
{
    private static readonly Guid Libreta = Guid.CreateVersion7();
    private static readonly Guid Termo = Guid.CreateVersion7();

    private readonly ComprasFalsas _compras = new();
    private readonly NuevaCompraViewModel _nueva;
    private bool? _cerradoConGuardado;

    public NuevaCompraViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _nueva = new NuevaCompraViewModel(_compras, new ProductosFalsos(), TimeProvider.System);
        _nueva.CerrarSolicitado += (_, guardado) => _cerradoConGuardado = guardado;
    }

    [Fact]
    public async Task Cargar_TraeProveedoresProductosYFechaDeHoy()
    {
        await _nueva.CargarAsync();

        _nueva.Proveedores.ShouldBe(["Temu"]);
        _nueva.Productos.Select(p => p.Texto).ShouldBe(["Libreta larga (LIB-01)", "Termo nylon"]);
        _nueva.Fecha.ShouldBe(DateTime.Today);
    }

    [Fact]
    public async Task ElegirProducto_ProponeSuPrecioReal()
    {
        await _nueva.CargarAsync();

        _nueva.ProductoSeleccionado = _nueva.Productos[0];

        _nueva.Costo.ShouldBe("14.900");
    }

    [Fact]
    public async Task AgregarLineas_CalculaSubtotalYTotalConCargos()
    {
        await _nueva.CargarAsync();
        Agregar(0, "4", "15.000");
        Agregar(1, "5", "8.000");

        _nueva.Cargos = "10.000";

        _nueva.Lineas.Count.ShouldBe(2);
        _nueva.Subtotal.ShouldBe("$ 100.000");
        _nueva.Total.ShouldBe("$ 110.000");
        _nueva.ProductoSeleccionado.ShouldBeNull();
    }

    [Fact]
    public async Task AgregarElMismoProductoDosVeces_Avisa()
    {
        await _nueva.CargarAsync();
        Agregar(0, "4", "15.000");

        Agregar(0, "1", "15.000");

        _nueva.Lineas.Count.ShouldBe(1);
        _nueva.Aviso.Mensaje.ShouldContain("ya está en la compra");
    }

    [Theory]
    [InlineData("0", "15.000", "cantidad")]
    [InlineData("dos", "15.000", "cantidad")]
    [InlineData("2", "abc", "precio de compra")]
    public async Task AgregarConDatosInvalidos_Avisa(string cantidad, string costo, string mensaje)
    {
        await _nueva.CargarAsync();

        Agregar(0, cantidad, costo);

        _nueva.Lineas.ShouldBeEmpty();
        _nueva.Aviso.Mensaje.ShouldContain(mensaje);
    }

    [Fact]
    public async Task QuitarLinea_ActualizaTotales()
    {
        await _nueva.CargarAsync();
        Agregar(0, "4", "15.000");

        _nueva.QuitarLineaCommand.Execute(_nueva.Lineas[0]);

        _nueva.SinLineas.ShouldBeTrue();
        _nueva.Total.ShouldBe("$ 0");
    }

    [Fact]
    public async Task Guardar_EnviaLaCompraYCierra()
    {
        await _nueva.CargarAsync();
        _nueva.Proveedor = "Temu";
        Agregar(0, "4", "15.000");
        _nueva.Cargos = "2.000";

        await _nueva.GuardarCommand.ExecuteAsync(null);

        var datos = _compras.Registrada!;
        datos.Proveedor.ShouldBe("Temu");
        datos.CargosAdicionales.ShouldBe(2_000m);
        datos.Lineas.Single().ShouldBe(new LineaNueva(Libreta, 4, 15_000m));
        _cerradoConGuardado.ShouldBe(true);
    }

    [Fact]
    public async Task Guardar_ErrorDelServicio_SeMuestraYNoCierra()
    {
        await _nueva.CargarAsync();
        _compras.Error = "Agregue al menos un producto a la compra.";

        await _nueva.GuardarCommand.ExecuteAsync(null);

        _nueva.Aviso.Mensaje.ShouldBe("Agregue al menos un producto a la compra.");
        _cerradoConGuardado.ShouldBeNull();
    }

    private void Agregar(int indice, string cantidad, string costo)
    {
        _nueva.ProductoSeleccionado = _nueva.Productos[indice];
        _nueva.Cantidad = cantidad;
        _nueva.Costo = costo;
        _nueva.AgregarLineaCommand.Execute(null);
    }

    private sealed class ProductosFalsos : IServicioDeProductos
    {
        public Task<IReadOnlyList<ProductoEnBodega>> ListarBodegaAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<ProductoResumen>> ListarActivosAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ProductoResumen>>(
            [
                new(Libreta, "LIB-01", "Libreta larga", "Libretas", 14_900m, 48_000m, 3, null, null, true),
                new(Termo, null, "Termo nylon", "Termos", 7_000m, 18_000m, 0, null, null, true),
            ]);

        public Task<ProductoDetalle?> ObtenerAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado<Guid>> CrearAsync(ProductoEditado datos, int stockInicial, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado> EditarAsync(Guid id, ProductoEditado datos, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<IReadOnlyList<OpcionDeLista>> ListarCategoriasAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado<OpcionDeLista>> CrearCategoriaAsync(string? nombre, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado<string>> PrepararImagenAsync(string rutaOrigen, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public void DescartarImagen(string imagenId) => throw new NotSupportedException();
    }
}
