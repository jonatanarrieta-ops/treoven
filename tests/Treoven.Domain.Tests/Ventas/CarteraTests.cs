using System.Globalization;
using Treoven.Domain.Ventas;

namespace Treoven.Domain.Tests.Ventas;

public sealed class CarteraTests
{
    [Theory]
    [InlineData("2026-11-01", null, 50)]
    [InlineData("2026-11-01", "2026-12-11", 10)]
    [InlineData("2026-11-01", "2026-03-05", 50)] // abono de una deuda vieja ya cerrada
    [InlineData("2026-12-25", null, 0)]
    public void DiasSinAbonar_CuentaDesdeLoMasReciente(string venta, string? abono, int esperado) =>
        Cartera.DiasSinAbonar(Fecha(venta), abono is null ? null : Fecha(abono), new DateOnly(2026, 12, 21)).ShouldBe(esperado);

    // Un abono con fecha de otro día se guarda a medianoche: el del mismo día de la venta también cuenta.
    [Theory]
    [InlineData("2026-12-18T10:00", null, false)]
    [InlineData("2026-12-18T10:00", "2026-09-03T10:00", false)]
    [InlineData("2026-12-18T10:00", "2026-12-17T23:59", false)]
    [InlineData("2026-12-18T10:00", "2026-12-18T00:00", true)]
    [InlineData("2026-12-18T10:00", "2026-12-18T10:00", true)]
    [InlineData("2026-12-18T10:00", "2026-12-20T08:00", true)]
    public void AbonoDeLaDeuda_NoTomaElDeUnaDeudaYaCerrada(string venta, string? abono, bool esDeEsta)
    {
        DateTime? fecha = abono is null ? null : Fecha(abono);

        Cartera.AbonoDeLaDeuda(Fecha(venta), fecha).ShouldBe(esDeEsta ? fecha : null);
    }

    [Theory]
    [InlineData(30, false)]
    [InlineData(31, true)]
    public void EstaVencida_DesdeElDia31(int dias, bool esperado) => Cartera.EstaVencida(dias).ShouldBe(esperado);

    [Theory]
    [InlineData(1_000_000, 1, 99)]
    [InlineData(1_000_000, 999_999, 0)]
    [InlineData(112_000, 60_000, 46)]
    [InlineData(112_000, 112_000, 0)]
    [InlineData(112_000, 0, 100)]
    [InlineData(0, 0, 100)]
    public void PorcentajePagado_NoLlegaACienMientrasDeba(int total, int saldo, int esperado) =>
        Cartera.PorcentajePagado(total, saldo).ShouldBe(esperado);

    private static DateTime Fecha(string texto) => DateTime.Parse(texto, CultureInfo.InvariantCulture);
}
