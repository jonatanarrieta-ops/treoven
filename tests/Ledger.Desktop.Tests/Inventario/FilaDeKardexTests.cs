using System.Globalization;
using Ledger.Application.Inventario;
using Ledger.Desktop.Inventario;
using Ledger.Domain.Inventario;
using static Ledger.Desktop.Tests.Inventario.InventarioFalso;

namespace Ledger.Desktop.Tests.Inventario;

public sealed class FilaDeKardexTests
{
    private static readonly DateTime Fecha = new(2026, 12, 22, 10, 14, 0);
    private static readonly DateOnly Hoy = new(2026, 12, 22);

    public FilaDeKardexTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");

    [Theory]
    [InlineData(TipoMovimiento.StockInicial, 15, SentidoDeMovimiento.Entra, "+15", "Stock inicial", "Al crear el producto")]
    [InlineData(TipoMovimiento.EntradaCompra, 1_250, SentidoDeMovimiento.Entra, "+1.250", "Compra N° 12", "10:14 a. m.")]
    [InlineData(TipoMovimiento.ReversionAnulacionCompra, -20, SentidoDeMovimiento.Sale, "−20", "Compra N° 12 anulada", "Salieron de la tienda")]
    [InlineData(TipoMovimiento.SalidaVenta, -2, SentidoDeMovimiento.Sale, "−2", "Venta N° 31", "10:14 a. m.")]
    [InlineData(TipoMovimiento.DevolucionAnulacionVenta, 1, SentidoDeMovimiento.Entra, "+1", "Venta N° 31 anulada", "Volvió a la tienda")]
    [InlineData(TipoMovimiento.DevolucionAnulacionVenta, 3, SentidoDeMovimiento.Entra, "+3", "Venta N° 31 anulada", "Volvieron a la tienda")]
    [InlineData(TipoMovimiento.AjusteNegativo, -1, SentidoDeMovimiento.Ajuste, "−1", "Ajuste: conteo físico", "10:14 a. m.")]
    [InlineData(TipoMovimiento.AjustePositivo, 1, SentidoDeMovimiento.Ajuste, "+1", "Ajuste: conteo físico", "10:14 a. m.")]
    public void Fila_DiceQuePasoYCuantasUnidades(
        TipoMovimiento tipo, int cantidad, SentidoDeMovimiento sentido, string signo, string titulo, string detalle)
    {
        var fila = Fila(De(tipo, cantidad, 5, Fecha, compra: 12, venta: 31, motivo: "Conteo físico"));

        (fila.Sentido, fila.Signo, fila.Titulo, Normal(fila.Detalle)).ShouldBe((sentido, signo, titulo, detalle));
    }

    [Fact]
    public void Compra_DiceElCambioDelPrecioRealSoloSiCambio()
    {
        Fila(De(TipoMovimiento.EntradaCompra, 20, 28, Fecha, 52_592m, 50_000m, compra: 12)).Detalle
            .ShouldBe("El precio real pasó de $ 50.000 a $ 52.592");
        Normal(Fila(De(TipoMovimiento.EntradaCompra, 20, 28, Fecha, 50_000m, 50_000m, compra: 12)).Detalle).ShouldBe("10:14 a. m.");
        Normal(Fila(De(TipoMovimiento.EntradaCompra, 20, 28, Fecha, 50_000m, null, compra: 12)).Detalle).ShouldBe("10:14 a. m.");
    }

    // Se ve en pesos enteros: "pasó de $ 52.857 a $ 52.857" no diría nada.
    [Theory]
    [InlineData(50_000, 52_857.14, "El precio real pasó de $ 50.000 a $ 52.857")]
    [InlineData(52_857.14, 52_857.49, "10:14 a. m.")]
    [InlineData(52_857.49, 52_857.5, "El precio real pasó de $ 52.857 a $ 52.858")]
    public void Compra_ConCentavosEnElPromedio_LosRedondea(double antes, double despues, string esperado) =>
        Normal(Fila(De(TipoMovimiento.EntradaCompra, 20, 28, Fecha, (decimal)despues, (decimal)antes, compra: 12)).Detalle).ShouldBe(esperado);

    [Fact]
    public void CambioDePrecioReal_LlevaSignoPesosEnVezDeMasOMenos()
    {
        var fila = Fila(De(TipoMovimiento.AjusteDeCosto, 0, 5, Fecha, 52_000m, 50_000m));

        (fila.Sentido, fila.Signo, fila.Titulo).ShouldBe((SentidoDeMovimiento.Ajuste, "$", "Cambio de precio real"));
        fila.Detalle.ShouldBe("El precio real pasó de $ 50.000 a $ 52.000");
        fila.Lectura.ShouldBe("Cambio de precio real, El precio real pasó de $ 50.000 a $ 52.000, quedaban 5");
    }

    [Theory]
    [InlineData(26, true, "Quedan")]
    [InlineData(1, true, "Queda")]
    [InlineData(0, false, "Quedaban")]
    [InlineData(1, false, "Quedaba")]
    public void Rotulo_ConcuerdaConLaCantidadYElTiempo(int queda, bool esElUltimo, string esperado) =>
        Fila(De(TipoMovimiento.SalidaVenta, -2, queda, Fecha), esElUltimo).Rotulo.ShouldBe(esperado);

    [Fact]
    public void Lectura_DiceLasUnidadesConPalabras()
    {
        Normal(Fila(De(TipoMovimiento.SalidaVenta, -2, 26, Fecha, venta: 31), esElUltimo: true).Lectura)
            .ShouldBe("Venta N° 31, salen 2, 10:14 a. m., quedan 26");
        Normal(Fila(De(TipoMovimiento.AjustePositivo, 1, 9, Fecha, motivo: "Conteo")).Lectura)
            .ShouldBe("Ajuste: conteo, entra 1, 10:14 a. m., quedaban 9");
    }

    private static FilaDeKardex Fila(MovimientoDeKardex movimiento, bool esElUltimo = false) =>
        new(movimiento, DiaDeKardex.De(movimiento.Fecha, Hoy), esElUltimo);

    // "a. m." lleva un espacio de los que no se parten.
    private static string Normal(string texto) => texto.Replace('\u00A0', ' ');
}
