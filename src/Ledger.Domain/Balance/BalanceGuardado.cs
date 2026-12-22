using Ledger.Domain.Common;

namespace Ledger.Domain.Balance;

public sealed record IndicadoresDeBalance(
    Money VentasBrutas,
    Money Comisiones,
    Money CostoVendido,
    Money GastosFijos,
    Money GastosVariables,
    Money Compras,
    Money DineroRecibido,
    Money PorCobrar,
    int UnidadesEnStock,
    Money InventarioACosto,
    Money InventarioAPrecioDeVenta)
{
    public Money VentasNetas => VentasBrutas - Comisiones;

    public Money UtilidadBruta => VentasNetas - CostoVendido;

    public Money Gastos => GastosFijos + GastosVariables;

    // RF-BAL-02: las compras no se restan (son inventario); lo que se resta es el costo de lo que se vendió.
    public Money UtilidadNeta => UtilidadBruta - Gastos;

    // Sin ventas ni gastos no hay nada que comparar (por ejemplo, el mes anterior a empezar a usar el programa).
    public bool TieneMovimientos => VentasBrutas > Money.Cero || Gastos > Money.Cero;

    // Para mostrar. Los costos promedio traen centavos: se redondea cada componente y los subtotales salen de ahí, así lo
    // que se ve suma exacto.
    public IndicadoresDeBalance EnPesos() => new(
        VentasBrutas.EnPesos(),
        Comisiones.EnPesos(),
        CostoVendido.EnPesos(),
        GastosFijos.EnPesos(),
        GastosVariables.EnPesos(),
        Compras.EnPesos(),
        DineroRecibido.EnPesos(),
        PorCobrar.EnPesos(),
        UnidadesEnStock,
        InventarioACosto.EnPesos(),
        InventarioAPrecioDeVenta.EnPesos());
}

// RF-BAL-04: copia de los indicadores de un periodo para el historial. No cierra nada: los datos se pueden corregir.
public sealed class BalanceGuardado : Entidad
{
    private BalanceGuardado()
    {
        Indicadores = null!;
    }

    public DateOnly Desde { get; private set; }

    public DateOnly Hasta { get; private set; }

    public DateTime FechaGuardado { get; private set; }

    public IndicadoresDeBalance Indicadores { get; private set; }

    public static Resultado<BalanceGuardado> Crear(
        DateOnly desde, DateOnly hasta, IndicadoresDeBalance indicadores, DateTime ahora)
    {
        ArgumentNullException.ThrowIfNull(indicadores);
        return desde > hasta
            ? Resultado.Fallo<BalanceGuardado>("La fecha \"Desde\" no puede ser posterior a \"Hasta\".")
            : Resultado.Exito(new BalanceGuardado { Desde = desde, Hasta = hasta, Indicadores = indicadores, FechaGuardado = ahora });
    }
}
