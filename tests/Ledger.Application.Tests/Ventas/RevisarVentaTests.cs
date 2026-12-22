using Ledger.Application.Tests.Dobles;
using Ledger.Application.Ventas;

namespace Ledger.Application.Tests.Ventas;

// Revisar dice lo mismo que diría registrar, antes de guardar nada.
public sealed class RevisarVentaTests
{
    private readonly VentasEnMemoria _repositorio = new();
    private readonly ServicioDeVentas _servicio;
    private readonly NuevaVenta _contado;

    public RevisarVentaTests()
    {
        _servicio = new ServicioDeVentas(_repositorio, TimeProvider.System);
        Guid libreta = _repositorio.AgregarProducto(costo: 15_000m, stock: 5);
        _contado = new NuevaVenta(
            null, null, VentasEnMemoria.TiendaFisica, EsCredito: false, null, VentasEnMemoria.Efectivo, 0m,
            [new LineaVentaNueva(libreta, 2, 45_000m)], null);
    }

    public static TheoryData<string, string> Rechazos => new()
    {
        { "crédito sin cliente", "Una venta a crédito necesita el cliente: escriba su nombre." },
        { "abono mayor que el total", "El abono no puede ser mayor que el total de la venta." },
        { "fecha pasada", "La fecha acordada no puede ser anterior a hoy." },
        { "sin método", "Elija el método de pago." },
        { "método que ya no existe", "Elija el método de pago." },
        { "sin existencias", "No hay suficiente stock de \"Libreta\": hay 5 y se quieren vender 6." },
        { "producto que ya no existe", "Uno de los productos de la venta ya no existe." },
        { "canal que ya no existe", "Elija el canal de venta." },
        { "comisión fuera de rango", "La comisión debe estar entre 0 % y 100 %." },
    };

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Theory]
    [MemberData(nameof(Rechazos))]
    public async Task LoQueRegistrarRechaza_LoDiceRevisarConElMismoMensaje(string caso, string mensaje)
    {
        var venta = Con(caso);

        (await _servicio.RevisarAsync(venta, Cancelacion)).Error.ShouldBe(mensaje);
        (await _servicio.RegistrarAsync(venta, Cancelacion)).Error.ShouldBe(mensaje);
    }

    [Fact]
    public async Task UnaVentaBuena_PasaYNoSeGuarda()
    {
        (await _servicio.RevisarAsync(_contado with { Cliente = "Laura" }, Cancelacion)).EsExitoso.ShouldBeTrue();

        _repositorio.Ventas.ShouldBeEmpty();
        _repositorio.Movimientos.ShouldBeEmpty();
        _repositorio.Guardados.ShouldBe(0);
        (await _servicio.ObtenerOpcionesAsync(Cancelacion)).Clientes.ShouldBeEmpty();
    }

    private NuevaVenta Con(string caso)
    {
        var credito = _contado with { Cliente = "Laura", EsCredito = true };
        var linea = _contado.Lineas[0];
        return caso switch
        {
            "crédito sin cliente" => credito with { Cliente = null },
            "abono mayor que el total" => credito with { AbonoInicial = 90_001m },
            "fecha pasada" => credito with { FechaAcordada = new DateOnly(2020, 1, 1) },
            "sin método" => _contado with { MetodoPagoId = null },
            "método que ya no existe" => _contado with { MetodoPagoId = Guid.CreateVersion7() },
            "sin existencias" => _contado with { Lineas = [linea with { Cantidad = 6 }] },
            "producto que ya no existe" => _contado with { Lineas = [linea with { ProductoId = Guid.CreateVersion7() }] },
            "canal que ya no existe" => _contado with { CanalVentaId = Guid.CreateVersion7() },
            "comisión fuera de rango" => _contado with { PorcentajeComision = 101m },
            _ => throw new ArgumentOutOfRangeException(nameof(caso), caso, "Caso desconocido."),
        };
    }
}
