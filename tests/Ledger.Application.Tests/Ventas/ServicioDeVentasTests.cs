using Ledger.Application.Tests.Dobles;
using Ledger.Application.Ventas;
using Ledger.Domain.Common;
using Ledger.Domain.Inventario;
using Ledger.Domain.Productos;
using Ledger.Domain.Ventas;

namespace Ledger.Application.Tests.Ventas;

public sealed class ServicioDeVentasTests
{
    private static readonly Guid TiendaFisica = VentasEnMemoria.TiendaFisica;
    private static readonly Guid Efectivo = VentasEnMemoria.Efectivo;

    private readonly VentasEnMemoria _repositorio = new();
    private readonly ServicioDeVentas _servicio;
    private readonly Guid _libreta;

    public ServicioDeVentasTests()
    {
        _servicio = new ServicioDeVentas(_repositorio, TimeProvider.System);
        _libreta = _repositorio.AgregarProducto(costo: 15_000m, stock: 5);
    }

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    private NuevaVenta Venta(
        string? cliente = null, bool credito = false, decimal abono = 0m, decimal? comision = null, Guid? metodo = null) =>
        new(cliente, null, TiendaFisica, credito, comision, metodo ?? Efectivo, abono,
            [new LineaVentaNueva(_libreta, 2, 45_000m)], null);

    [Fact]
    public async Task Registrar_DeContado_GuardaVentaMovimientosYDevuelveElNumero()
    {
        var resultado = await _servicio.RegistrarAsync(Venta(), Cancelacion);

        var venta = _repositorio.Ventas.Single();
        resultado.Valor.ShouldBe(new VentaRegistrada(venta.Id, 1));
        venta.Cliente.ShouldBeNull();
        venta.TotalBruto.ShouldBe(Money.De(90_000m));
        _repositorio.Productos[_libreta].StockActual.ShouldBe(3);
        _repositorio.Movimientos.Single().Tipo.ShouldBe(TipoMovimiento.SalidaVenta);
        (await _servicio.RegistrarAsync(Venta(), Cancelacion)).Valor.Numero.ShouldBe(2);
    }

    [Fact]
    public async Task Registrar_DeContadoEnEfectivo_ElPagoLoDice()
    {
        await _servicio.RegistrarAsync(Venta(), Cancelacion);
        await _servicio.RegistrarAsync(Venta(metodo: VentasEnMemoria.Transferencia), Cancelacion);

        _repositorio.Ventas.Select(v => v.Pagos.Single().EnEfectivo).ShouldBe([true, false]);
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

    [Fact]
    public async Task Registrar_ACredito_PasaLaFechaAcordada()
    {
        var fecha = DateOnly.FromDateTime(DateTime.Now).AddDays(8);

        await _servicio.RegistrarAsync(Venta("Laura", credito: true) with { FechaAcordada = fecha }, Cancelacion);

        _repositorio.Ventas.Single().FechaAcordada.ShouldBe(fecha);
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
        (await _servicio.RegistrarAsync(Venta() with { CanalVentaId = Guid.CreateVersion7() }, Cancelacion)).Error
            .ShouldBe("Elija el canal de venta.");
        (await _servicio.RegistrarAsync(Venta(metodo: Guid.CreateVersion7()), Cancelacion)).Error.ShouldBe("Elija el método de pago.");
        _repositorio.Ventas.ShouldBeEmpty();
    }

    [Fact]
    public async Task Registrar_ProductoInexistente_Falla()
    {
        var datos = Venta() with { Lineas = [new LineaVentaNueva(Guid.CreateVersion7(), 1, 1m)] };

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
