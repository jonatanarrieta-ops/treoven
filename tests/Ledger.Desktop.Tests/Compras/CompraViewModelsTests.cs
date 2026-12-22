using System.Globalization;
using Ledger.Application.Compras;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Desktop.Compras;
using Ledger.Domain.Common;
using Ledger.Desktop.Tests.Dobles;

namespace Ledger.Desktop.Tests.Compras;

public sealed class CompraViewModelsTests
{
    private static readonly Guid Libreta = Guid.CreateVersion7();
    private static readonly Guid Termo = Guid.CreateVersion7();
    private static readonly Guid CompraTres = Guid.CreateVersion7();

    private readonly ComprasFalsas _compras = new();
    private readonly NuevaCompraViewModel _nueva;
    private bool? _cerradoConGuardado;

    public CompraViewModelsTests()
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

    [Fact]
    public async Task Detalle_AnularSinMotivo_AvisaSinPreguntar()
    {
        var dialogos = new DialogosFalsos();
        var detalle = new DetalleCompraViewModel(_compras, dialogos);
        await detalle.CargarAsync(CompraTres);

        await detalle.AnularCommand.ExecuteAsync(null);

        detalle.Aviso.Mensaje.ShouldBe("Escriba el motivo de la anulación.");
        dialogos.Preguntas.ShouldBe(0);
    }

    [Fact]
    public async Task Detalle_AnularConfirmado_AnulaYMarcaCambios()
    {
        var detalle = new DetalleCompraViewModel(_compras, new DialogosFalsos());
        await detalle.CargarAsync(CompraTres);
        detalle.MotivoAnulacion = "Se registró dos veces";

        await detalle.AnularCommand.ExecuteAsync(null);

        _compras.Anulada.ShouldBe((CompraTres, "Se registró dos veces"));
        detalle.HuboCambios.ShouldBeTrue();
        detalle.Titulo.ShouldBe("Compra N° 3");
        detalle.Total.ShouldBe(62_000m);
    }

    private void Agregar(int indice, string cantidad, string costo)
    {
        _nueva.ProductoSeleccionado = _nueva.Productos[indice];
        _nueva.Cantidad = cantidad;
        _nueva.Costo = costo;
        _nueva.AgregarLineaCommand.Execute(null);
    }

    [Fact]
    public async Task Lista_DosBusquedasCruzadas_MuestraSoloLaUltimaSinRepetirFilas()
    {
        var lista = new ComprasViewModel(_compras, new VentanasSinUso(), TimeProvider.System);
        await lista.CargarAsync();
        _compras.Retener = true;

        lista.MostrarAnuladas = true;
        lista.MostrarAnuladas = false;
        var primera = Guid.CreateVersion7();
        var segunda = Guid.CreateVersion7();
        _compras.Responder(1, [Compra(segunda)]);
        _compras.Responder(0, [Compra(primera), Compra(segunda)]);
        await Task.Yield();

        lista.Compras.Select(c => c.Id).ShouldBe([segunda]);
    }

    private static CompraResumen Compra(Guid id) => new(id, 1, new DateOnly(2026, 12, 3), "Temu", 4, 60_000m, false, null);

    private sealed class VentanasSinUso : IVentanasDeCompras
    {
        public Task<bool> RegistrarAsync() => throw new NotSupportedException();

        public Task<bool> VerAsync(Guid compraId) => throw new NotSupportedException();
    }

    private sealed class ComprasFalsas : IServicioDeCompras
    {
        private readonly List<TaskCompletionSource<IReadOnlyList<CompraResumen>>> _pendientes = [];

        // Deja las búsquedas sin responder hasta llamar a Responder, para cruzarlas.
        public bool Retener { get; set; }

        public void Responder(int busqueda, IReadOnlyList<CompraResumen> compras) => _pendientes[busqueda].SetResult(compras);

        public NuevaCompra? Registrada { get; private set; }

        public (Guid, string?)? Anulada { get; private set; }

        public string? Error { get; set; }

        public Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OpcionDeLista>>([new(Guid.CreateVersion7(), "Temu")]);

        public Task<IReadOnlyList<CompraResumen>> BuscarAsync(FiltroCompras filtro, CancellationToken cancellationToken = default)
        {
            if (!Retener)
            {
                return Task.FromResult<IReadOnlyList<CompraResumen>>([]);
            }

            var pendiente = new TaskCompletionSource<IReadOnlyList<CompraResumen>>();
            _pendientes.Add(pendiente);
            return pendiente.Task;
        }

        public Task<CompraDetalle?> ObtenerAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<CompraDetalle?>(new CompraDetalle(
                id, 3, new DateOnly(2026, 12, 3), "Temu", null, null, 2_000m, false, null, null,
                [new LineaDetalle("Libreta larga", "LIB-01", 4, 15_000m, 15_500m)]));

        public Task<Resultado<Guid>> RegistrarAsync(NuevaCompra datos, CancellationToken cancellationToken = default)
        {
            if (Error is not null)
            {
                return Task.FromResult(Resultado.Fallo<Guid>(Error));
            }

            Registrada = datos;
            return Task.FromResult(Resultado.Exito(Guid.CreateVersion7()));
        }

        public Task<Resultado> AnularAsync(Guid id, string? motivo, CancellationToken cancellationToken = default)
        {
            Anulada = (id, motivo);
            return Task.FromResult(Resultado.Exito());
        }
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
