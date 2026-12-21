using Ledger.Application.Tests.Dobles;
using Ledger.Application.Ventas;
using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Ledger.Domain.Ventas;

namespace Ledger.Application.Tests.Ventas;

public sealed class ServicioDeVentasTests
{
    private const int TiendaFisica = VentasEnMemoria.TiendaFisica;
    private const int Efectivo = VentasEnMemoria.Efectivo;

    private readonly VentasEnMemoria _repositorio = new();
    private readonly ServicioDeVentas _servicio;

    public ServicioDeVentasTests()
    {
        _servicio = new ServicioDeVentas(_repositorio, TimeProvider.System);
        _repositorio.AgregarProducto(1, costo: 15_000m, stock: 5);
    }

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    private static NuevaVenta Venta(
        string? cliente = null, bool credito = false, decimal abono = 0m, decimal? comision = null, int? metodo = Efectivo) =>
        new(cliente, null, TiendaFisica, credito, comision, metodo, abono, [new LineaVentaNueva(1, 2, 45_000m)]);

    [Fact]
    public async Task Registrar_DeContado_GuardaVentaMovimientosYDevuelveElNumero()
    {
        var resultado = await _servicio.RegistrarAsync(Venta(), Cancelacion);

        resultado.Valor.ShouldBe(1);
        var venta = _repositorio.Ventas.Single();
        venta.Cliente.ShouldBeNull();
        venta.TotalBruto.ShouldBe(Money.De(90_000m));
        _repositorio.Productos[1].StockActual.ShouldBe(3);
        _repositorio.Movimientos.Single().Tipo.ShouldBe(TipoMovimiento.SalidaVenta);
    }

    [Fact]
    public async Task Registrar_ClienteNuevo_LoCreaYElMismoEscritoDistintoNoSeDuplica()
    {
        await _servicio.RegistrarAsync(Venta("María José"), Cancelacion);

        await _servicio.RegistrarAsync(Venta(" maria jose ") with { Contacto = "3001234567" }, Cancelacion);

        _repositorio.Ventas.Select(v => v.Cliente).Distinct().Count().ShouldBe(1);
        _repositorio.Ventas[0].Cliente!.Contacto.ShouldBe("3001234567");
    }

    [Fact]
    public async Task Registrar_CreditoConComision_ElClienteDebeElBruto()
    {
        await _servicio.RegistrarAsync(Venta("Laura", credito: true, abono: 10_000m, comision: 10m), Cancelacion);

        var venta = _repositorio.Ventas.Single();
        venta.Comision.ShouldBe(Money.De(9_000m));
        venta.Saldo.ShouldBe(Money.De(80_000m));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(100.01)]
    public async Task Registrar_ComisionFueraDeRango_Falla(double comision)
    {
        var resultado = await _servicio.RegistrarAsync(Venta(comision: (decimal)comision), Cancelacion);

        resultado.Error.ShouldBe("La comisión debe estar entre 0 % y 100 %.");
        _repositorio.Ventas.ShouldBeEmpty();
    }

    [Fact]
    public async Task Registrar_CanalOMetodoInexistente_Falla()
    {
        (await _servicio.RegistrarAsync(Venta() with { CanalVentaId = 99 }, Cancelacion)).Error
            .ShouldBe("Elija el canal de venta.");
        (await _servicio.RegistrarAsync(Venta(metodo: 99), Cancelacion)).Error.ShouldBe("Elija el método de pago.");
        _repositorio.Ventas.ShouldBeEmpty();
    }

    [Fact]
    public async Task Registrar_ProductoInexistente_Falla()
    {
        var datos = Venta() with { Lineas = [new LineaVentaNueva(7, 1, 1m)] };

        (await _servicio.RegistrarAsync(datos, Cancelacion)).Error.ShouldBe("Uno de los productos de la venta ya no existe.");
    }

    [Fact]
    public async Task Registrar_ErrorDelDominio_NoGuardaNada()
    {
        var resultado = await _servicio.RegistrarAsync(Venta(credito: true), Cancelacion);

        resultado.Error.ShouldBe("Una venta a crédito necesita el cliente: escriba su nombre.");
        _repositorio.Ventas.ShouldBeEmpty();
    }

    [Fact]
    public async Task ObtenerOpciones_TraeCanalesMetodosYClientes()
    {
        await _servicio.RegistrarAsync(Venta("Laura"), Cancelacion);

        var opciones = await _servicio.ObtenerOpcionesAsync(Cancelacion);

        opciones.Canales.Single().Nombre.ShouldBe("Tienda física");
        opciones.MetodosPago.Select(m => m.Nombre).ShouldBe(["Efectivo", "Transferencia"]);
        opciones.Clientes.Single().Nombre.ShouldBe("Laura");
    }
}
