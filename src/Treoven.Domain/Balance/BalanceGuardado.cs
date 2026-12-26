using Treoven.Domain.Common;

namespace Treoven.Domain.Balance;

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

    // RF-BAL-02: las compras no se restan porque son inventario.
    public Money UtilidadNeta => UtilidadBruta - Gastos;

    public bool TieneMovimientos => VentasBrutas > Money.Cero || Gastos > Money.Cero;

    // Los subtotales salen de los componentes ya redondeados, para que las filas sumen exactamente lo que se ve.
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

// Es una copia de las cifras y no cierra el periodo, cuyos datos se pueden seguir corrigiendo (RF-BAL-04).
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
