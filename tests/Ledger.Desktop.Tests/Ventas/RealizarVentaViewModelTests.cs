using System.Globalization;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Desktop.Ventas;
using Ledger.Domain.Common;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Tests.Ventas;

public sealed class RealizarVentaViewModelTests
{
    private static readonly Guid Efectivo = Guid.CreateVersion7();
    private static readonly Guid Termo = Guid.CreateVersion7();
    private static readonly Guid VentaSiete = Guid.CreateVersion7();

    private readonly VentasFalsas _ventas = new();
    private readonly RealizarVentaViewModel _vm;

    public RealizarVentaViewModelTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _vm = new RealizarVentaViewModel(_ventas, new ProductosFalsos(), new ImagenesFalsas());
    }

    private async Task AgregarAsync(int indice, string cantidad = "1", string precio = "")
    {
        if (_vm.Productos.Count == 0)
        {
            await _vm.CargarAsync();
        }

        _vm.ProductoSeleccionado = _vm.Productos[indice];
        _vm.Cantidad = cantidad;
        _vm.Precio = precio;
        _vm.AgregarCommand.Execute(null);
    }

    [Fact]
    public async Task Cargar_TraeProductosCanalesYMetodosConLosPrimerosElegidos()
    {
        await _vm.CargarAsync();

        _vm.Productos.Select(p => p.Producto.Nombre).ShouldBe(["Libreta larga", "Termo nylon"]);
        _vm.CanalSeleccionado!.Nombre.ShouldBe("Tienda física");
        _vm.MetodoSeleccionado!.Nombre.ShouldBe("Efectivo");
        _vm.Categorias[0].Nombre.ShouldBe("Todas las categorías");
    }

    [Fact]
    public async Task Buscar_IgnoraTildesYMayusculasYFiltraPorCodigo()
    {
        await _vm.CargarAsync();

        _vm.Texto = "LÍBRETA";
        _vm.Productos.Single().Producto.Nombre.ShouldBe("Libreta larga");

        _vm.Texto = "lib-01";
        _vm.Productos.Single().Producto.Nombre.ShouldBe("Libreta larga");
    }

    [Fact]
    public async Task Agregar_UsaElPrecioDeListaYSumaSiElProductoYaEsta()
    {
        await AgregarAsync(0, "1");
        await AgregarAsync(0, "2");

        var linea = _vm.Lineas.Single();
        linea.Cantidad.ShouldBe(3);
        linea.PrecioUnitario.ShouldBe(48_000m);
        _vm.Bruto.ShouldBe("$ 144.000");
    }

    [Fact]
    public async Task Agregar_ConPrecioEscrito_UsaEsePrecio()
    {
        await AgregarAsync(0, "1", "45.000");

        _vm.Lineas.Single().PrecioUnitario.ShouldBe(45_000m);
    }

    [Fact]
    public async Task Agregar_PorDebajoDelPrecioReal_AgregaYAvisa()
    {
        await AgregarAsync(0, "1", "10.000");

        _vm.Lineas.Count.ShouldBe(1);
        _vm.Aviso.Severidad.ShouldBe(InfoBarSeverity.Warning);
        _vm.Aviso.Mensaje.ShouldContain("por debajo de su precio real");
    }

    [Fact]
    public async Task Agregar_MasQueElStockContandoLoQueYaEstaEnLaVenta_Avisa()
    {
        await AgregarAsync(0, "2");

        await AgregarAsync(0, "2");

        _vm.Lineas.Single().Cantidad.ShouldBe(2);
        _vm.Aviso.Mensaje.ShouldBe("No hay suficiente stock de \"Libreta larga\": hay 3 y en la venta ya van 2.");
    }

    [Fact]
    public async Task Comision_SoloCuentaConLaCasillaMarcada()
    {
        await AgregarAsync(0, "1");
        _vm.Comision = "10";

        _vm.ComisionValor.ShouldBe("$ 0");

        _vm.AplicarComision = true;

        _vm.ComisionValor.ShouldBe("$ 4.800");
        _vm.Neto.ShouldBe("$ 43.200");
    }

    [Fact]
    public async Task Credito_MuestraLoQueQuedaDebiendo()
    {
        await AgregarAsync(0, "1");
        _vm.EsCredito = true;

        _vm.Abono = "8.000";

        _vm.Saldo.ShouldBe("$ 40.000");
    }

    [Fact]
    public async Task Confirmar_EnviaLaVentaLimpiaYMuestraElNumero()
    {
        await AgregarAsync(1, "2", "15.000");
        _vm.Cliente = "Laura";
        _vm.EsCredito = true;
        _vm.Abono = "10.000";
        _vm.AplicarComision = true;
        _vm.Comision = "7,5";

        await _vm.ConfirmarCommand.ExecuteAsync(null);

        var datos = _ventas.Registrada!;
        datos.Cliente.ShouldBe("Laura");
        datos.EsCredito.ShouldBeTrue();
        datos.AbonoInicial.ShouldBe(10_000m);
        datos.PorcentajeComision.ShouldBe(7.5m);
        datos.MetodoPagoId.ShouldBe(Efectivo);
        datos.Lineas.Single().ShouldBe(new LineaVentaNueva(Termo, 2, 15_000m));
        _vm.Aviso.Mensaje.ShouldBe("Venta N° 7 registrada.");
        _vm.SinLineas.ShouldBeTrue();
        _vm.Cliente.ShouldBeEmpty();
        _vm.EsCredito.ShouldBeFalse();
        _vm.AplicarComision.ShouldBeFalse();
    }

    [Fact]
    public async Task Confirmar_SinCasillaDeComision_NoEnviaPorcentaje()
    {
        await AgregarAsync(0, "1");
        _vm.Comision = "10";

        await _vm.ConfirmarCommand.ExecuteAsync(null);

        _ventas.Registrada!.PorcentajeComision.ShouldBeNull();
    }

    [Fact]
    public async Task Confirmar_ErrorDelServicio_SeMuestraYNoLimpia()
    {
        await AgregarAsync(0, "1");
        _vm.EsCredito = true;
        _ventas.Error = "Una venta a crédito necesita el cliente: escriba su nombre.";

        await _vm.ConfirmarCommand.ExecuteAsync(null);

        _vm.Aviso.Mensaje.ShouldBe(_ventas.Error);
        _vm.Lineas.Count.ShouldBe(1);
        _vm.EsCredito.ShouldBeTrue();
    }

    [Fact]
    public async Task ElegirClienteGuardado_ProponeSuContacto()
    {
        await _vm.CargarAsync();

        _vm.Cliente = "laura";

        _vm.Contacto.ShouldBe("3001234567");
    }

    private sealed class VentasFalsas : IServicioDeVentas
    {
        public NuevaVenta? Registrada { get; private set; }

        public string? Error { get; set; }

        public Task<OpcionesDeVenta> ObtenerOpcionesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new OpcionesDeVenta(
                [
                    new CanalResumen(Guid.CreateVersion7(), "Tienda física", false),
                    new CanalResumen(Guid.CreateVersion7(), "WhatsApp", true),
                ],
                [new OpcionDeLista(Efectivo, "Efectivo"), new OpcionDeLista(Guid.CreateVersion7(), "Transferencia")],
                [new ClienteResumen(Guid.CreateVersion7(), "Laura", "3001234567")]));

        public Task<Resultado<VentaRegistrada>> RegistrarAsync(NuevaVenta datos, CancellationToken cancellationToken = default)
        {
            if (Error is not null)
            {
                return Task.FromResult(Resultado.Fallo<VentaRegistrada>(Error));
            }

            Registrada = datos;
            return Task.FromResult(Resultado.Exito(new VentaRegistrada(VentaSiete, 7)));
        }

        public Task<Resultado> AnularAsync(Guid id, string? motivo, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Resultado> CorregirComisionAsync(Guid id, decimal? porcentaje, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<Resultado> EditarAsync(Guid id, DatosDeVentaEditados datos, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class ProductosFalsos : IServicioDeProductos
    {
        public Task<IReadOnlyList<ProductoResumen>> BuscarAsync(FiltroProductos filtro, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ProductoResumen>>(
            [
                new(Guid.CreateVersion7(), "LIB-01", "Libreta larga", "Libretas", 14_900m, 48_000m, 3, null, null, true),
                new(Termo, null, "Termo nylon", "Termos", 7_000m, 18_000m, 5, null, "abc", true),
            ]);

        public Task<IReadOnlyList<OpcionDeLista>> ListarCategoriasAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<OpcionDeLista>>([new(Guid.CreateVersion7(), "Libretas"), new(Guid.CreateVersion7(), "Termos")]);

        public Task<Resultado<OpcionDeLista>> CrearCategoriaAsync(string? nombre, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ProductoDetalle?> ObtenerAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado<Guid>> CrearAsync(ProductoEditado datos, int stockInicial, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado> EditarAsync(Guid id, ProductoEditado datos, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado<string>> PrepararImagenAsync(string rutaOrigen, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public void DescartarImagen(string imagenId) => throw new NotSupportedException();
    }

    private sealed class ImagenesFalsas : IAlmacenDeImagenes
    {
        public Task<Resultado<string>> GuardarAsync(string rutaOrigen, CancellationToken cancellationToken) => throw new NotSupportedException();

        public void Eliminar(string imagenId) => throw new NotSupportedException();

        public string RutaDetalle(string imagenId) => $"detalle/{imagenId}.jpg";

        public string RutaMiniatura(string imagenId) => $"miniaturas/{imagenId}.jpg";
    }
}
