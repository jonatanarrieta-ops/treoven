using Ledger.Application.Inventario;
using Ledger.Desktop.Inventario;
using Ledger.Domain.Inventario;

namespace Ledger.Desktop.Tests.Inventario;

public sealed class TextoDeMovimientoTests
{
    [Theory]
    [InlineData(TipoMovimiento.EntradaCompra, "Textiles del Norte", "Compra a Textiles del Norte", "Compra N° 12, Textiles del Norte")]
    [InlineData(TipoMovimiento.ReversionAnulacionCompra, "Textiles del Norte", "Compra a Textiles del Norte (anulada)", "Compra N° 12 anulada, Textiles del Norte")]
    [InlineData(TipoMovimiento.SalidaVenta, "Carolina Ríos", "Venta a Carolina Ríos", "Venta N° 31")]
    [InlineData(TipoMovimiento.SalidaVenta, null, "Venta de mostrador", "Venta N° 31")]
    [InlineData(TipoMovimiento.DevolucionAnulacionVenta, "Carolina Ríos", "Venta a Carolina Ríos (anulada)", "Venta N° 31 anulada")]
    public void ComprasYVentas_PorLaPersonaOPorElNumero(TipoMovimiento tipo, string? contraparte, string titulo, string conNumero)
    {
        var movimiento = Movimiento(tipo, null, contraparte);

        TextoDeMovimiento.Titulo(movimiento).ShouldBe(titulo);
        TextoDeMovimiento.TituloConNumero(movimiento).ShouldBe(conNumero);
    }

    [Theory]
    [InlineData(TipoMovimiento.StockInicial, null, "Stock inicial")]
    [InlineData(TipoMovimiento.AjusteDeCosto, null, "Cambio de precio real")]
    [InlineData(TipoMovimiento.AjusteNegativo, "Conteo físico", "Ajuste: conteo físico")]
    [InlineData(TipoMovimiento.AjustePositivo, "DIAN", "Ajuste: DIAN")]
    public void LosDemas_SeLlamanIgualEnLosDosSitios(TipoMovimiento tipo, string? motivo, string esperado)
    {
        var movimiento = Movimiento(tipo, motivo, null);

        TextoDeMovimiento.Titulo(movimiento).ShouldBe(esperado);
        TextoDeMovimiento.TituloConNumero(movimiento).ShouldBe(esperado);
    }

    private static MovimientoDeKardex Movimiento(TipoMovimiento tipo, string? motivo, string? contraparte) =>
        new(new DateTime(2026, 12, 1, 9, 0, 0), tipo, 1, 15_600m, 5, motivo, 12, 31, 15_600m, null, contraparte);
}
