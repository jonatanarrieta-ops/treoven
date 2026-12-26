using Treoven.Domain.Balance;
using Treoven.Domain.Common;

namespace Treoven.Domain.Tests.Balance;

public sealed class BalanceGuardadoTests
{
    private static readonly IndicadoresDeBalance Ejemplo = new(
        VentasBrutas: Money.De(1_000_000m),
        Comisiones: Money.De(50_000m),
        CostoVendido: Money.De(300_000m),
        GastosFijos: Money.De(400_000m),
        GastosVariables: Money.De(30_000m),
        Compras: Money.De(900_000m),
        DineroRecibido: Money.De(800_000m),
        PorCobrar: Money.De(200_000m),
        UnidadesEnStock: 40,
        InventarioACosto: Money.De(500_000m),
        InventarioAPrecioDeVenta: Money.De(1_400_000m));

    [Fact]
    public void Indicadores_LasComprasNoSeRestanDeLaUtilidad()
    {
        Ejemplo.VentasNetas.ShouldBe(Money.De(950_000m));
        Ejemplo.UtilidadBruta.ShouldBe(Money.De(650_000m));
        Ejemplo.Gastos.ShouldBe(Money.De(430_000m));
        Ejemplo.UtilidadNeta.ShouldBe(Money.De(220_000m));
    }

    [Fact]
    public void EnPesos_RedondeaCadaComponente_YLosSubtotalesSalenDeAhi()
    {
        var enPesos = new IndicadoresDeBalance(
            VentasBrutas: Money.De(1_000_000.50m),
            Comisiones: Money.De(50_000.49m),
            CostoVendido: Money.De(300_000.50m),
            GastosFijos: Money.De(400_000.50m),
            GastosVariables: Money.De(30_000.50m),
            Compras: Money.De(900_000.75m),
            DineroRecibido: Money.De(800_000.25m),
            PorCobrar: Money.De(200_000.51m),
            UnidadesEnStock: 40,
            InventarioACosto: Money.De(500_000.99m),
            InventarioAPrecioDeVenta: Money.De(1_400_000.01m)).EnPesos();

        enPesos.ShouldBe(new IndicadoresDeBalance(
            Money.De(1_000_001m), Money.De(50_000m), Money.De(300_001m), Money.De(400_001m), Money.De(30_001m),
            Money.De(900_001m), Money.De(800_000m), Money.De(200_001m), 40, Money.De(500_001m), Money.De(1_400_000m)));

        // La exacta es 219.998,51: redondeada aparte daría 219.999 y las filas no sumarían.
        enPesos.UtilidadNeta.ShouldBe(Money.De(219_998m));
    }

    [Fact]
    public void Crear_ValidaElRango()
    {
        var ahora = new DateTime(2026, 12, 31, 18, 0, 0);

        BalanceGuardado.Crear(new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 1), Ejemplo, ahora).Error
            .ShouldBe("La fecha \"Desde\" no puede ser posterior a \"Hasta\".");
        var guardado = BalanceGuardado.Crear(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), Ejemplo, ahora).Valor;
        guardado.FechaGuardado.ShouldBe(ahora);
        guardado.Indicadores.UtilidadNeta.ShouldBe(Money.De(220_000m));
    }
}
