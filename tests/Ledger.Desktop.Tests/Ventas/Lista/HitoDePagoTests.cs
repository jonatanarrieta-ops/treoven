using System.Globalization;
using Ledger.Application.Ventas;
using Ledger.Desktop.Ventas.Lista;
using Ledger.Domain.Ventas;
using static Ledger.Desktop.Tests.Ventas.Lista.DatosDeVentas;

namespace Ledger.Desktop.Tests.Ventas.Lista;

public sealed class HitoDePagoTests
{
    private static readonly DateOnly Hoy = new(2027, 1, 1);
    private static readonly DateTime Vendida = new(2026, 12, 31, 15, 10, 0);

    public HitoDePagoTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");

    [Fact]
    public void De_VentaACredito_PoneAbonosYLoQueFalta()
    {
        var inicial = Pago(Vendida, 52_000m, "Efectivo");
        var abono = Pago(new DateTime(2027, 1, 1, 9, 5, 0), 20_000m, "Nequi");

        HitoDePago.De(Credito([inicial, abono], new DateOnly(2027, 1, 2)), Hoy).ShouldBe(
        [
            new HitoDePago(TipoDeHito.Pago, "Abono inicial · Efectivo", "Ayer, 3:10 p.\u00a0m.", 52_000m, inicial),
            new HitoDePago(TipoDeHito.Pago, "Abono · Nequi", "Hoy, 9:05 a.\u00a0m.", 20_000m, abono, TieneRecibo: true),
            new HitoDePago(TipoDeHito.Falta, "Saldo pendiente", "Acordó pagar el 2 ene.", 40_000m, null),
        ]);
    }

    [Fact]
    public void De_CreditoSinAbonosNiFecha_SoloDiceLoQueFalta() =>
        HitoDePago.De(Credito([], null), Hoy).ShouldBe(
            [new HitoDePago(TipoDeHito.Falta, "Saldo pendiente", "Sin fecha acordada", 40_000m, null)]);

    [Fact]
    public void De_CreditoYaPagado_NoPoneLoQueFalta() =>
        HitoDePago.De(Credito([Pago(Vendida, 112_000m, "Efectivo")], null) with { Saldo = 0m }, Hoy)
            .ShouldHaveSingleItem().Tipo.ShouldBe(TipoDeHito.Pago);

    [Fact]
    public void De_VentaDeContado_PoneUnSoloPago()
    {
        var venta = Credito([Pago(Vendida, 112_000m, "Efectivo")], null) with { Condicion = CondicionDePago.Contado, Saldo = 0m };

        HitoDePago.De(venta, Hoy).ShouldHaveSingleItem().Titulo.ShouldBe("Pago · Efectivo");
    }

    [Fact]
    public void De_AbonoAnulado_MuestraElMotivo()
    {
        var pago = Pago(new DateTime(2027, 1, 1, 9, 5, 0), 20_000m, "Nequi") with
        {
            Anulado = true,
            MotivoAnulacion = "Se registró dos veces",
        };

        var hito = HitoDePago.De(Credito([pago], null), Hoy)[0];

        hito.Tipo.ShouldBe(TipoDeHito.Anulado);
        hito.Cuando.ShouldBe("Hoy, 9:05 a.\u00a0m. · Anulado: Se registró dos veces");
    }

    [Fact]
    public void De_VentaAnulada_NoMuestraLoQueFalta() =>
        HitoDePago.De(Credito([Pago(Vendida, 52_000m, "Efectivo")], null) with { Anulada = true }, Hoy)
            .ShouldHaveSingleItem().Tipo.ShouldBe(TipoDeHito.Pago);

    // Un abono de otro día se guarda sin hora.
    [Theory]
    [InlineData(2026, 12, 31, "Ayer")]
    [InlineData(2026, 12, 20, "20 dic. 2026")]
    public void De_AbonoSinHora_SoloDiceElDia(int anio, int mes, int dia, string esperado) =>
        HitoDePago.De(
            Credito([Pago(new DateTime(anio, mes, dia), 20_000m, "Nequi") with { Registrado = new DateTime(2027, 1, 1, 9, 5, 0) }], null),
            Hoy)[0].Cuando.ShouldBe(esperado);

    // Igual que en su recibo: esa sí es la hora en que se pagó.
    [Fact]
    public void De_AbonoAnotadoJustoAMedianoche_DiceLaHora() =>
        HitoDePago.De(Credito([Pago(new DateTime(2027, 1, 1), 20_000m, "Nequi")], null), Hoy)[0].Cuando
            .ShouldBe("Hoy, 12:00 a.\u00a0m.");

    // Vendida justo a medianoche: un abono anotado después para ese día queda con la misma fecha.
    [Fact]
    public void De_AbonoConLaFechaDeLaVentaAnotadoDespues_NoEsElInicial()
    {
        var medianoche = new DateTime(2026, 12, 31);
        var inicial = Pago(medianoche, 52_000m, "Efectivo");
        var abono = Pago(medianoche, 20_000m, "Nequi") with { Registrado = new DateTime(2027, 1, 1, 9, 5, 0) };

        HitoDePago.De(Credito([inicial, abono], null) with { Fecha = medianoche, Saldo = 0m }, Hoy).Select(h => h.Titulo)
            .ShouldBe(["Abono inicial · Efectivo", "Abono · Nequi"]);
    }

    // El pago hecho al vender va en el recibo de la venta. Los demás tienen el suyo, también los anulados.
    [Fact]
    public void Hitos_ElAbonoTieneReciboYElInicialNo()
    {
        var inicial = Pago(Vendida, 52_000m, "Efectivo");
        var abono = Pago(new DateTime(2027, 1, 1, 9, 5, 0), 20_000m, "Nequi");
        var anulado = abono with { Id = Guid.CreateVersion7(), Anulado = true, MotivoAnulacion = "Se registró dos veces" };

        var hitos = HitoDePago.De(Credito([inicial, abono, anulado], null), Hoy);

        hitos.Select(h => h.TieneRecibo).ShouldBe([false, true, true, false]);
        hitos[1].NombreDelRecibo.ShouldBe("Recibo del abono de $ 20.000");
        hitos[1].NombreAlAnular.ShouldBe("Anular el abono de $ 20.000");
    }

    private static PagoRegistrado Pago(DateTime fecha, decimal monto, string metodo) =>
        PagoVigente(Guid.CreateVersion7(), fecha, monto, metodo, Efectivo);

    private static VentaDetalle Credito(IReadOnlyList<PagoRegistrado> pagos, DateOnly? acordada) => new(
        VentaDos, 2, Vendida, "Laura", null, "Tienda", Tienda, CondicionDePago.Credito, 112_000m, 0m, 0m, 40_000m, false, null, null,
        [], pagos, acordada);
}
