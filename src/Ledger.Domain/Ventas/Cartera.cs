namespace Ledger.Domain.Ventas;

// Antigüedad de lo que debe un cliente.
public static class Cartera
{
    public const int DiasDeVencimiento = 30;

    // Un abono anterior a la venta con saldo más antigua es de una deuda ya cerrada. Se comparan los días: el abono que se
    // anota después, con la fecha de la venta, se guarda a medianoche.
    public static DateTime? AbonoDeLaDeuda(DateTime ventaConSaldoMasAntigua, DateTime? ultimoAbono) =>
        ultimoAbono?.Date >= ventaConSaldoMasAntigua.Date ? ultimoAbono : null;

    public static int DiasSinAbonar(DateTime ventaConSaldoMasAntigua, DateTime? ultimoAbono, DateOnly hoy)
    {
        var desde = AbonoDeLaDeuda(ventaConSaldoMasAntigua, ultimoAbono) ?? ventaConSaldoMasAntigua;
        return Math.Max(0, hoy.DayNumber - DateOnly.FromDateTime(desde).DayNumber);
    }

    public static bool EstaVencida(int diasSinAbonar) => diasSinAbonar > DiasDeVencimiento;
}
