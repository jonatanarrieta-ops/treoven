using Ledger.Application.Inventario;
using Ledger.Desktop.Inventario;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Domain.Common;
using Ledger.Domain.Inventario;

namespace Ledger.Desktop.Tests.Inventario;

public sealed class KardexViewModelTests
{
    private static readonly Guid Libreta = Guid.CreateVersion7();

    private readonly InventarioFalso _servicio = new();
    private readonly DialogosFalsos _dialogos = new();
    private readonly KardexViewModel _viewModel;

    public KardexViewModelTests() => _viewModel = new KardexViewModel(_servicio, _dialogos);

    [Theory]
    [InlineData(TipoMovimiento.EntradaCompra, 3, null, "Compra N° 3")]
    [InlineData(TipoMovimiento.ReversionAnulacionCompra, 3, null, "Compra N° 3 anulada")]
    [InlineData(TipoMovimiento.SalidaVenta, null, 12, "Venta N° 12")]
    [InlineData(TipoMovimiento.DevolucionAnulacionVenta, null, 12, "Venta N° 12 anulada")]
    public void Fila_NombraLaCompraOLaVentaPorSuNumero(TipoMovimiento tipo, int? compra, int? venta, string esperado)
    {
        var fila = new FilaKardex(new MovimientoDeKardex(
            new DateTime(2026, 12, 1, 9, 0, 0), tipo, 1, 15_600m, 5, null, compra, venta, 15_600m, null, null));

        fila.Tipo.ShouldBe(esperado);
    }

    [Fact]
    public async Task Cargar_MuestraProductoStockYMovimientos()
    {
        await _viewModel.CargarAsync(Libreta);

        _viewModel.Producto.ShouldBe("Libreta larga (LIB-01)");
        _viewModel.StockActual.ShouldBe(5);
        var fila = _viewModel.Movimientos.Single();
        fila.Tipo.ShouldBe("Stock inicial");
        fila.Entrada.ShouldBe(5);
        fila.Salida.ShouldBeNull();
    }

    [Fact]
    public async Task Cargar_ProductoQueYaNoExiste_AvisaSinFallar()
    {
        _servicio.Existe = false;

        (await _viewModel.CargarAsync(Guid.CreateVersion7())).ShouldBeFalse();

        _dialogos.UltimoAviso.ShouldBe("Ese producto ya no existe. La lista se va a actualizar.");
    }

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, -2)]
    public async Task Ajustar_EnviaLaCantidadConElSentidoElegido(bool entra, int esperado)
    {
        await _viewModel.CargarAsync(Libreta);
        _viewModel.EsEntrada = entra;
        _viewModel.Cantidad = " 2 ";
        _viewModel.Motivo = "Conteo físico";

        await _viewModel.AjustarCommand.ExecuteAsync(null);

        _servicio.UltimoAjuste.ShouldBe((Libreta, esperado, "Conteo físico"));
        _viewModel.HuboCambios.ShouldBeTrue();
        _viewModel.Cantidad.ShouldBeEmpty();
        _viewModel.Motivo.ShouldBeEmpty();
        _viewModel.Aviso.Mensaje.ShouldStartWith("Ajuste registrado.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("dos")]
    public async Task Ajustar_CantidadInvalida_AvisaSinLlamarAlServicio(string cantidad)
    {
        await _viewModel.CargarAsync(Libreta);
        _viewModel.Cantidad = cantidad;
        _viewModel.Motivo = "Daño";

        await _viewModel.AjustarCommand.ExecuteAsync(null);

        _servicio.UltimoAjuste.ShouldBeNull();
        _viewModel.Aviso.Mensaje.ShouldContain("número entero mayor que cero");
        _viewModel.HuboCambios.ShouldBeFalse();
    }

    [Fact]
    public async Task Ajustar_ErrorDelServicio_SeMuestraYConservaLoEscrito()
    {
        await _viewModel.CargarAsync(Libreta);
        _viewModel.EsEntrada = false;
        _viewModel.Cantidad = "9";
        _viewModel.Motivo = "Pérdida";
        _servicio.Error = "No se pueden sacar 9 unidades: solo hay 5.";

        await _viewModel.AjustarCommand.ExecuteAsync(null);

        _viewModel.Aviso.Mensaje.ShouldBe("No se pueden sacar 9 unidades: solo hay 5.");
        _viewModel.Cantidad.ShouldBe("9");
        _viewModel.HuboCambios.ShouldBeFalse();
    }

    [Fact]
    public async Task Filtrar_EnviaLasFechasComoDias()
    {
        await _viewModel.CargarAsync(Libreta);
        _viewModel.Desde = new DateTime(2026, 12, 1, 15, 30, 0);
        _viewModel.Hasta = new DateTime(2026, 12, 2);

        await _viewModel.FiltrarCommand.ExecuteAsync(null);

        _servicio.UltimaConsulta.ShouldBe((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2)));
    }

    [Fact]
    public async Task QuitarFiltro_ConsultaTodo()
    {
        await _viewModel.CargarAsync(Libreta);
        _viewModel.Desde = new DateTime(2026, 12, 1);

        await _viewModel.QuitarFiltroCommand.ExecuteAsync(null);

        _viewModel.Desde.ShouldBeNull();
        _servicio.UltimaConsulta.ShouldBe((null, null));
    }

    private sealed class InventarioFalso : IServicioDeInventario
    {
        public (Guid, int, string?)? UltimoAjuste { get; private set; }

        public (DateOnly?, DateOnly?)? UltimaConsulta { get; private set; }

        public string? Error { get; set; }

        public bool Existe { get; set; } = true;

        public Task<KardexDeProducto?> ConsultarKardexAsync(
            Guid productoId, DateOnly? desde = null, DateOnly? hasta = null, CancellationToken cancellationToken = default)
        {
            UltimaConsulta = (desde, hasta);
            if (!Existe)
            {
                return Task.FromResult<KardexDeProducto?>(null);
            }

            MovimientoDeKardex inicial = new(
                new DateTime(2026, 12, 1, 9, 0, 0), TipoMovimiento.StockInicial, 5, 15_600m, 5, null, null, null, 15_600m, null, null);
            return Task.FromResult<KardexDeProducto?>(new KardexDeProducto(productoId, "LIB-01", "Libreta larga", 5, [inicial]));
        }

        public Task<IReadOnlyList<MovimientoDeKardex>> UltimosMovimientosAsync(
            Guid productoId, int cantidad, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<Resultado> AjustarAsync(
            Guid productoId, int cantidad, string? motivo, CancellationToken cancellationToken = default)
        {
            if (Error is not null)
            {
                return Task.FromResult(Resultado.Fallo(Error));
            }

            UltimoAjuste = (productoId, cantidad, motivo);
            return Task.FromResult(Resultado.Exito());
        }
    }
}
