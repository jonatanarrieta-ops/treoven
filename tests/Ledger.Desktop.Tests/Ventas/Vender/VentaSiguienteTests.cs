using System.Globalization;
using Ledger.Desktop.Tests.Dobles;
using Ledger.Desktop.Ventas.Vender;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Tests.Ventas.Vender;

// La venta que sigue, mientras la anterior todavía lee los productos o los Ajustes.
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

    // La primera termina de leer mientras la segunda se guarda: no puede soltar lo que impide cobrarla dos veces.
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

    // Lo que termina de fondo no quita un error que todavía no se ha leído, termine bien o mal.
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

    // Cobra la primera y deja pendiente solo su lectura: la siguiente lee sin demora.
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
