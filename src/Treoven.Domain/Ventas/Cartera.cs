namespace Treoven.Domain.Ventas;

public static class Cartera
{
    public const int DiasDeVencimiento = 30;

    // Se comparan los días porque un abono anotado después, con la fecha de la venta, se guarda a medianoche.
    public static DateTime? AbonoDeLaDeuda(DateTime ventaConSaldoMasAntigua, DateTime? ultimoAbono) =>
        ultimoAbono?.Date >= ventaConSaldoMasAntigua.Date ? ultimoAbono : null;

    public static int DiasSinAbonar(DateTime ventaConSaldoMasAntigua, DateTime? ultimoAbono, DateOnly hoy)
    {
        var desde = AbonoDeLaDeuda(ventaConSaldoMasAntigua, ultimoAbono) ?? ventaConSaldoMasAntigua;
        return Math.Max(0, hoy.DayNumber - DateOnly.FromDateTime(desde).DayNumber);
    }

    public static bool EstaVencida(int diasSinAbonar) => diasSinAbonar > DiasDeVencimiento;

    // Se redondea hacia abajo para que no llegue a 100 mientras se deba un peso.
    public static int PorcentajePagado(decimal total, decimal saldo) =>
        total > 0 ? (int)Math.Floor((total - saldo) * 100 / total) : 100;
}
