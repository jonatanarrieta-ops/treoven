using System.Globalization;
using Ledger.Application.Ventas;
using Ledger.Desktop.Ventas.Clientes;
using Ledger.Domain.Ventas;
using static Ledger.Desktop.Tests.Ventas.Clientes.DatosDeClientes;

namespace Ledger.Desktop.Tests.Ventas.Clientes;

public sealed class TarjetaDeClienteTests
{
    private static readonly DateOnly DiezDeEnero = new(2027, 1, 10);
    private static readonly DateOnly DosDeEnero = new(2027, 1, 2);

    public TarjetaDeClienteTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("es-CO");

    [Theory]
    [InlineData("2026-12-15T09:00", "Última compra: hoy")]
    [InlineData("2026-12-14T09:00", "Última compra: ayer")]
    [InlineData("2026-12-02T09:00", "Última compra: 2 dic.")]
    [InlineData(null, "Sin compras")]
    public void Nota_DeQuienNoDebe_DiceSuUltimaCompra(string? fecha, string esperada)
    {
        var cliente = Cliente(Laura, "Laura", compras: fecha is null ? 0 : 1) with
        {
            UltimaCompra = fecha is null ? null : DateTime.Parse(fecha, CultureInfo.InvariantCulture),
        };

        LaNota(TarjetaDeCliente.De(cliente, Hoy), esperada, enRojo: false);
    }

    // Vencida manda sobre todo lo demás: también si prometió pagar más adelante o si ya había abonado.
    [Fact]
    public void Nota_ConMasDeTreintaDias_DiceCuantosEnRojo()
    {
        LaNota(De(Deuda(1m, dias: 41)), "Hace 41 días sin abonar", enRojo: true);
        LaNota(De(Deuda(1m, dias: 31) with { FechaAcordada = Hoy.AddDays(5) }), "Hace 31 días sin abonar", enRojo: true);
        LaNota(De(Deuda(1m, dias: 41) with { UltimoAbono = new DateTime(2026, 11, 4) }), "Hace 41 días sin abonar", enRojo: true);
    }

    [Fact]
    public void Nota_ConLaFechaAcordadaPasada_DiceCualEraEnRojo() =>
        LaNota(De(Deuda(1m) with { FechaAcordada = DosDeEnero }, DiezDeEnero), "Quedó de pagar el 2 ene.", enRojo: true);

    [Fact]
    public void Nota_ConLaFechaAcordadaDeHoyEnAdelante_DiceQuePromete()
    {
        LaNota(De(Deuda(1m) with { FechaAcordada = DosDeEnero }, DosDeEnero.AddDays(-1)), "Promete: 2 ene.", enRojo: false);
        LaNota(De(Deuda(1m) with { FechaAcordada = DosDeEnero }, DosDeEnero), "Promete: 2 ene.", enRojo: false);
        LaNota(
            De(Deuda(1m) with { FechaAcordada = Hoy, UltimoAbono = new DateTime(2026, 12, 12) }), "Promete: 15 dic.", enRojo: false);
    }

    [Fact]
    public void Nota_DeQuienYaAbono_DiceCuando() =>
        LaNota(De(Deuda(1m) with { UltimoAbono = new DateTime(2026, 12, 12) }), "Último abono: 12 dic.", enRojo: false);

    [Theory]
    [InlineData(0, "Compró hoy")]
    [InlineData(3, "Hace 3 días sin abonar")]
    public void Nota_SiElUltimoAbonoFueDeUnaDeudaCerrada_NoLoNombra(int dias, string esperada)
    {
        var venta = Hoy.AddDays(-dias).ToDateTime(new TimeOnly(9, 0));
        var abono = new DateTime(2026, 9, 3);

        LaNota(De(Deuda(1m, dias: dias) with { UltimoAbono = Cartera.AbonoDeLaDeuda(venta, abono) }), esperada, enRojo: false);
    }

    [Theory]
    [InlineData(-1, "Quedó de pagar el 14 dic.", true)]
    [InlineData(0, "Promete: 15 dic.", false)]
    [InlineData(1, "Promete: 16 dic.", false)]
    public void Nota_LaFechaAcordadaDeHoyTodaviaNoHaPasado(int dias, string esperada, bool enRojo) =>
        LaNota(De(Deuda(1m) with { FechaAcordada = Hoy.AddDays(dias) }), esperada, enRojo);

    [Theory]
    [InlineData(0, "Compró hoy")]
    [InlineData(1, "Hace 1 día sin abonar")]
    [InlineData(5, "Hace 5 días sin abonar")]
    [InlineData(30, "Hace 30 días sin abonar")]
    public void Nota_SinAbonosNiFecha_CuentaLosDias(int dias, string esperada) =>
        LaNota(De(Deuda(1m, dias: dias)), esperada, enRojo: false);

    [Theory]
    [InlineData(2026, 3, 9, "Cliente desde marzo · 9 compras")]
    [InlineData(2025, 3, 1, "Cliente desde marzo de 2025 · 1 compra")]
    [InlineData(2026, 12, 0, "Cliente desde diciembre")]
    public void Antiguedad_PoneElAnioSoloSiEsOtro(int anio, int mes, int compras, string esperada)
    {
        var cliente = Cliente(Laura, "Laura", compras: compras) with { ClienteDesde = new DateTime(anio, mes, 5) };

        TarjetaDeCliente.De(cliente, Hoy).Antiguedad.ShouldBe(esperada);
    }

    [Fact]
    public void QuienDebeUnPeso_NoLlegaACien() => De(Deuda(1m, 1_000_000m)).ShouldSatisfyAllConditions(
        t => t.Debe.ShouldBe("$ 1"),
        t => t.Avance.ShouldBe(99),
        t => t.Pagado.ShouldBe("Pagó 99 %"));

    [Fact]
    public void QuienNoDebe_TieneLaBarraLlena() => TarjetaDeCliente.De(Cliente(Laura, "Laura Gómez"), Hoy).ShouldSatisfyAllConditions(
        t => t.Iniciales.ShouldBe("LG"),
        t => t.Debe.ShouldBe("No debe"),
        t => t.Avance.ShouldBe(100),
        t => t.Pagado.ShouldBeEmpty());

    [Fact]
    public void Lectura_DiceLoMismoQueSeVe()
    {
        De(Deuda(70_000m, dias: 41)).Lectura.ShouldBe("Laura, debe $ 70.000, pagó 12 %, hace 41 días sin abonar");
        TarjetaDeCliente.De(Cliente(Laura, "Laura"), Hoy).Lectura.ShouldBe("Laura, no debe, última compra: 2 dic.");
    }

    private static TarjetaDeCliente De(DeudaDeCliente deuda, DateOnly? hoy = null) =>
        TarjetaDeCliente.De(Cliente(Laura, "Laura", deuda), hoy ?? Hoy);

    private static void LaNota(TarjetaDeCliente tarjeta, string esperada, bool enRojo)
    {
        tarjeta.Nota.ShouldBe(esperada);
        tarjeta.NotaEnRojo.ShouldBe(enRojo);
    }
}
