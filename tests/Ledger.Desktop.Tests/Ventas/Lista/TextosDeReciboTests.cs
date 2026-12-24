using System.Globalization;
using Ledger.Application.Ventas;
using Ledger.Desktop.Ventas.Lista;
using Ledger.Domain.Ventas;
using static Ledger.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ledger.Desktop.Tests.Ventas.Lista;

// La venta de la maqueta: N° 9, el lunes 21, por $ 230.000.
public sealed class TextosDeReciboTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 24);
    private static readonly DateTime Vendida = new(2026, 12, 21, 15, 0, 0);
    private static readonly PagoRegistrado Inicial = Pago(Vendida, 50_000m);
    private static readonly PagoRegistrado DeHoy = Pago(new DateTime(2026, 12, 24, 11, 15, 0), 80_000m);

    public TextosDeReciboTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");

    [Fact]
    public void DeLaVenta_DiceComoQuedoEseDia() =>
        TextosDeRecibo.De(Venta(100_000m, Inicial, DeHoy), null, Hoy).ShouldBe(new TextosDeRecibo(
            "Recibo de venta N° 9", "Como quedó el lunes 21: abonó $ 50.000 y debía $ 180.000"));

    [Fact]
    public void DelAbono_DiceLoQuePagoYLoQueDebe() =>
        TextosDeRecibo.De(Venta(100_000m, Inicial, DeHoy), DeHoy.Id, Hoy).ShouldBe(new TextosDeRecibo(
            "Recibo de abono N° 9-1", "El abono de hoy: pagó $ 80.000 y debe $ 100.000"));

    // Después abonó más: lo que quedó debiendo ese día ya no es lo que debe.
    [Fact]
    public void DeUnAbonoAnteriorAOtro_DiceLoQueDebia()
    {
        var anterior = Pago(new DateTime(2026, 12, 22, 9, 0, 0), 30_000m);

        TextosDeRecibo.De(Venta(70_000m, Inicial, anterior, DeHoy), anterior.Id, Hoy).Detalle
            .ShouldBe("El abono del martes 22: pagó $ 30.000 y debía $ 150.000");
    }

    [Fact]
    public void DelAbonoQueSalda_DiceQueQuedoPagada()
    {
        var ultimo = Pago(new DateTime(2026, 12, 23, 9, 0, 0), 180_000m);

        TextosDeRecibo.De(Venta(0m, Inicial, ultimo), ultimo.Id, Hoy).Detalle
            .ShouldBe("El abono de ayer: pagó $ 180.000 y la venta quedó pagada");
    }

    [Fact]
    public void DeUnaVentaPagada_NoHablaDeDeuda() =>
        TextosDeRecibo.De(Venta(0m, Pago(Vendida, 230_000m)), null, new DateOnly(2026, 12, 21)).Detalle
            .ShouldBe("Como quedó hoy: pagó $ 230.000");

    [Fact]
    public void DeUnaVentaSinAbono_SoloDiceLoQueDebia() =>
        TextosDeRecibo.De(Venta(150_000m, DeHoy), null, Hoy).Detalle.ShouldBe("Como quedó el lunes 21: debía $ 230.000");

    // En una anulada ya no se debe nada.
    [Fact]
    public void DeUnAnulado_NoDiceQueDebe()
    {
        var anulado = DeHoy with { Anulado = true, FechaAnulacion = new DateTime(2026, 12, 24, 12, 0, 0), MotivoAnulacion = "Error" };
        var venta = Venta(100_000m, Inicial, DeHoy) with
        {
            Anulada = true, FechaAnulacion = new DateTime(2026, 12, 24, 12, 0, 0), MotivoAnulacion = "Error",
        };

        TextosDeRecibo.De(Venta(180_000m, Inicial, anulado), anulado.Id, Hoy).Detalle
            .ShouldBe("El abono de hoy: pagó $ 80.000 y debía $ 100.000");
        TextosDeRecibo.De(venta, DeHoy.Id, Hoy).Detalle.ShouldBe("El abono de hoy: pagó $ 80.000 y debía $ 100.000");
    }

    private static PagoRegistrado Pago(DateTime fecha, decimal monto) =>
        PagoVigente(Guid.CreateVersion7(), fecha, monto, "Nequi", Transferencia);

    private static VentaDetalle Venta(decimal saldo, params PagoRegistrado[] pagos) => new(
        VentaDos, 9, Vendida, "Carolina Ríos", null, "Tienda", Tienda, CondicionDePago.Credito, 230_000m, 0m, 0m, saldo, false, null, null,
        [], pagos, null);
}
