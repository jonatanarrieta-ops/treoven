using Ledger.Application.Ventas;
using Ledger.Domain.Configuracion;
using Ledger.Domain.Ventas;

namespace Ledger.Application.Tests.Ventas;

public sealed class ServicioDeRecibosTests
{
    private static readonly DateTime Vendida = new(2026, 12, 21, 15, 0, 0);

    private static readonly PagoRegistrado Abono = new(
        Guid.CreateVersion7(), Vendida.AddDays(3), Vendida.AddDays(3), 80_000m, "Nequi", Guid.CreateVersion7(), false, null, null);

    private readonly VentaYDocumento _dobles = new();

    private readonly ServicioDeRecibos _servicio;

    public ServicioDeRecibosTests() => _servicio = new(_dobles, _dobles);

    private static CancellationToken Cancelacion => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Crear_DeUnaVentaQueYaNoExiste_LoDice()
    {
        var resultado = await _servicio.CrearAsync(Guid.CreateVersion7(), null, FormatoDeRecibo.Tirilla, Cancelacion);

        resultado.Error.ShouldBe("La venta no existe.");
        _dobles.Pedidos.ShouldBeEmpty();
    }

    [Fact]
    public async Task Crear_SinPago_PideElDeLaVenta()
    {
        var resultado = await _servicio.CrearAsync(_dobles.Venta.Id, null, FormatoDeRecibo.Tirilla, Cancelacion);

        resultado.Valor.ShouldBe("Recibo 9.pdf");
        var (recibo, formato) = _dobles.Pedidos.ShouldHaveSingleItem();
        (recibo.Titulo, recibo.Saldo, formato).ShouldBe(("Recibo de venta", 230_000m, FormatoDeRecibo.Tirilla));
    }

    [Fact]
    public async Task Crear_DelAbono_PideElDelAbono()
    {
        var resultado = await _servicio.CrearAsync(_dobles.Venta.Id, Abono.Id, FormatoDeRecibo.MediaCarta, Cancelacion);

        resultado.Valor.ShouldBe("Recibo 9-1.pdf");
        var (recibo, formato) = _dobles.Pedidos.ShouldHaveSingleItem();
        (recibo.Titulo, recibo.Pagado, formato).ShouldBe(("Recibo de abono", 80_000m, FormatoDeRecibo.MediaCarta));
    }

    // Entre un recibo y otro se pudo corregir el cliente.
    [Fact]
    public async Task Crear_OtraVez_LeeLaVentaDeNuevo()
    {
        await _servicio.CrearAsync(_dobles.Venta.Id, null, FormatoDeRecibo.Tirilla, Cancelacion);
        _dobles.Venta = _dobles.Venta with { Cliente = "Carolina Ríos" };

        await _servicio.CrearAsync(_dobles.Venta.Id, null, FormatoDeRecibo.Tirilla, Cancelacion);

        _dobles.Pedidos.Select(p => p.Recibo.Cliente).ShouldBe([null, "Carolina Ríos"]);
    }

    private sealed class VentaYDocumento : IConsultaDeVentas, IDocumentoDeRecibo
    {
        public VentaDetalle Venta { get; set; } = new(
            Guid.CreateVersion7(), 9, Vendida, null, null, "Tienda", Guid.CreateVersion7(), CondicionDePago.Credito,
            230_000m, 0m, 0m, 150_000m, false, null, null,
            [new LineaVendida(Guid.CreateVersion7(), "Zapato formal negro", 1, 230_000m, null)], [Abono], null);

        public List<(Recibo Recibo, FormatoDeRecibo Formato)> Pedidos { get; } = [];

        public Task<VentaDetalle?> ObtenerDetalleAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(id == Venta.Id ? Venta : null);

        public Task<string> GuardarAsync(Recibo recibo, FormatoDeRecibo formato, CancellationToken cancellationToken = default)
        {
            Pedidos.Add((recibo, formato));
            return Task.FromResult($"Recibo {recibo.Numero}.pdf");
        }

        public Task<ResultadoDeVentas> BuscarAsync(FiltroVentas filtro, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> HayVentasAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
