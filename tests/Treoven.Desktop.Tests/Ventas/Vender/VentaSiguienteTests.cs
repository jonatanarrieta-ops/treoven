using System.Globalization;
using Treoven.Desktop.Tests.Dobles;
using Treoven.Desktop.Ventas.Vender;
using Wpf.Ui.Controls;

namespace Treoven.Desktop.Tests.Ventas.Vender;

public sealed class VentaSiguienteTests
{
    private readonly VentasFalsas _ventas = new();
    private readonly ProductosFalsos _productos = new();
    private readonly RecibosFalsos _recibos = new();
    private readonly TaskCompletionSource _lenta = new();
    private readonly VenderViewModel _vm;

    public VentaSiguienteTests()
    {
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");
        _vm = new VenderViewModel(
            _ventas, _productos, new ImagenesFalsas(), new VentanasDeCajaFalsas(),
            _recibos.ViewModel(), new RegistroFalso<VenderViewModel>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task F12_ConLaLecturaAnteriorPendiente_CobraUnaVezCadaVenta(bool productos)
    {
        var primera = await CobrarConLecturaLentaAsync(productos);
        await _vm.CobrarCommand.ExecuteAsync(null);
        _ventas.Llamadas.ShouldBe(1);

        _vm.AgregarCommand.Execute(_vm.Productos[1]);
        await _vm.CobrarCommand.ExecuteAsync(null);
        await _vm.CobrarCommand.ExecuteAsync(null);

        _ventas.Llamadas.ShouldBe(2);
        _ventas.Registrada!.Lineas.ShouldHaveSingleItem().ProductoId.ShouldBe(ProductosFalsos.Termo);
        _vm.Cobrada!.Total.ShouldBe("$ 18.000");
        _lenta.SetResult();
        await primera;
        (_vm.Cobrada!.Total, _ventas.Llamadas).ShouldBe(("$ 18.000", 2));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task F12Repetido_SiLaAnteriorTerminaMientrasSeGuarda_NoCobraDosVeces(bool productos)
    {
        var primera = await CobrarConLecturaLentaAsync(productos);
        var guardado = new TaskCompletionSource();
        _ventas.Registro = guardado.Task;
        _vm.AgregarCommand.Execute(_vm.Productos[1]);
        var segunda = _vm.CobrarCommand.ExecuteAsync(null);
        _ventas.Llamadas.ShouldBe(2);

        _lenta.SetResult();
        await primera;
        var repetida = _vm.CobrarCommand.ExecuteAsync(null);
        guardado.SetResult();
        await Task.WhenAll(segunda, repetida);

        _ventas.Llamadas.ShouldBe(2);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cobrar_SiSeAgregaOtroProductoMientrasSeGuarda_NoSePierde(bool escritoAntesDeCobrar)
    {
        await _vm.CargarAsync();
        _vm.AgregarCommand.Execute(_vm.Productos[0]);
        var guardado = new TaskCompletionSource();
        _ventas.Registro = guardado.Task;
        _vm.Texto = escritoAntesDeCobrar ? "TER-01" : string.Empty;
        var cobro = _vm.CobrarCommand.ExecuteAsync(null);

        _vm.Texto = "TER-01";
        _vm.AgregarBuscadoCommand.Execute(null);
        _vm.AgregarCommand.Execute(_vm.Productos[0]);

        _vm.Carrito.Lineas.ShouldHaveSingleItem().Producto.Producto.Id.ShouldBe(ProductosFalsos.Libreta);
        _vm.Texto.ShouldBe("TER-01");
        guardado.SetResult();
        await cobro;
        _ventas.Registrada!.Lineas.ShouldHaveSingleItem().ProductoId.ShouldBe(ProductosFalsos.Libreta);
        (_vm.HayCobrada, _vm.SinLineas, _vm.Texto).ShouldBe((true, true, "TER-01"));

        _vm.AgregarBuscadoCommand.Execute(null);
        _vm.Carrito.Lineas.ShouldHaveSingleItem().Producto.Producto.Id.ShouldBe(ProductosFalsos.Termo);
        _vm.Texto.ShouldBeEmpty();
    }

    [Fact]
    public async Task LaLecturaQueLlegaTarde_NoVaciaLaVentaNueva()
    {
        var primera = await CobrarConLecturaLentaAsync(productos: true);
        _vm.AgregarCommand.Execute(_vm.Productos[1]);
        var linea = _vm.Carrito.Lineas.Single();
        linea.TextoPrecio = "15.000";
        _vm.Cobro.EsCredito = true;
        _vm.Cobro.Cliente = "Pedro";
        _vm.Cobro.MetodoSeleccionado = _vm.Cobro.MetodosPago[1];
        _productos.CambiarStock(ProductosFalsos.Termo, 2);

        _lenta.SetResult();
        await primera;

        _vm.Carrito.Lineas.Single().ShouldBeSameAs(linea);
        (linea.TextoPrecio, linea.Producto.Producto.StockActual).ShouldBe(("15.000", 2));
        (_vm.Cobro.EsCredito, _vm.Cobro.Cliente, _vm.Cobro.MetodoSeleccionado!.Nombre).ShouldBe((true, "Pedro", "Transferencia"));
    }

    [Fact]
    public async Task LaLecturaQueLlegaTarde_NoReemplazaProductosMasNuevos()
    {
        var primera = await CobrarConLecturaLentaAsync(productos: true);
        _vm.AgregarCommand.Execute(_vm.Productos[1]);
        _productos.CambiarStock(ProductosFalsos.Termo, 4);
        await _vm.CobrarCommand.ExecuteAsync(null);
        _vm.Productos[1].Producto.StockActual.ShouldBe(4);

        // Lo que traiga la de antes se distingue por este número.
        _productos.CambiarStock(ProductosFalsos.Termo, 99);
        _lenta.SetResult();
        await primera;

        _vm.Productos[1].Producto.StockActual.ShouldBe(4);
    }

    [Fact]
    public async Task SiLaLecturaFallaConOtraVentaEmpezada_DiceCualQuedoGuardada()
    {
        var primera = await CobrarConLecturaLentaAsync(productos: true);
        _vm.AgregarCommand.Execute(_vm.Productos[1]);

        _lenta.SetException(new InvalidOperationException());
        await primera;

        _vm.Aviso.EstaVisible.ShouldBeTrue();
        _vm.Aviso.Mensaje.ShouldStartWith("La venta N° 7 sí quedó guardada, pero");
        _vm.Carrito.Lineas.ShouldHaveSingleItem();
        _ventas.Llamadas.ShouldBe(1);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LaLecturaQueLlegaTarde_NoQuitaElErrorDeLaVentaNueva(bool falla)
    {
        const string Error = "No hay suficiente stock.";
        var primera = await CobrarConLecturaLentaAsync(productos: true);
        _vm.AgregarCommand.Execute(_vm.Productos[1]);
        _ventas.Error = Error;
        await _vm.CobrarCommand.ExecuteAsync(null);
        _vm.Aviso.Mensaje.ShouldBe(Error);
        _productos.CambiarStock(ProductosFalsos.Termo, 2);

        if (falla)
        {
            _lenta.SetException(new InvalidOperationException());
        }
        else
        {
            _lenta.SetResult();
        }

        await primera;

        (_vm.Aviso.EstaVisible, _vm.Aviso.Severidad, _vm.Aviso.Mensaje).ShouldBe((true, InfoBarSeverity.Error, Error));
        _vm.AgregarCommand.Execute(_vm.Productos[1]);
        _vm.Aviso.EstaVisible.ShouldBeFalse("Al cambiar la venta sí se va");
    }

    private async Task<Task> CobrarConLecturaLentaAsync(bool productos)
    {
        await _vm.CargarAsync();
        _vm.AgregarCommand.Execute(_vm.Productos[0]);
        (productos ? (Action<Task>)(t => _ventas.Lectura = t) : t => _recibos.Configuracion.Lectura = t)(_lenta.Task);
        var cobro = _vm.CobrarCommand.ExecuteAsync(null);
        (_ventas.Lectura, _recibos.Configuracion.Lectura) = (Task.CompletedTask, Task.CompletedTask);
        (_vm.HayCobrada, cobro.IsCompleted).ShouldBe((true, false));
        return cobro;
    }
}
