using System.Globalization;
using Ledger.Domain.Ventas;

namespace Ledger.Domain.Tests.Ventas;

public sealed class CarteraTests
{
    [Theory]
    [InlineData("2026-11-01", null, 50)]
    [InlineData("2026-11-01", "2026-12-11", 10)]
    [InlineData("2026-11-01", "2026-03-05", 50)] // abono de una deuda vieja ya cerrada
    [InlineData("2026-12-25", null, 0)]
    public void DiasSinAbonar_CuentaDesdeLoMasReciente(string venta, string? abono, int esperado) =>
        Cartera.DiasSinAbonar(Fecha(venta), abono is null ? null : Fecha(abono), new DateOnly(2026, 12, 21)).ShouldBe(esperado);

    [Theory]
    [InlineData(30, false)]
    [InlineData(31, true)]
    public void EstaVencida_DesdeElDia31(int dias, bool esperado) => Cartera.EstaVencida(dias).ShouldBe(esperado);

    private static DateTime Fecha(string texto) => DateTime.Parse(texto, CultureInfo.InvariantCulture);
}
