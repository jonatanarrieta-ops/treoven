using Ledger.Domain.Balance;
using Ledger.Domain.Common;

namespace Ledger.Application.Balance;

public interface IServicioDeBalance
{
    Task<BalanceDelPeriodo> CalcularAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default);

    Task<Resultado> GuardarAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BalanceResumen>> ListarGuardadosAsync(CancellationToken cancellationToken = default);

    Task<Resultado> EliminarGuardadoAsync(Guid id, CancellationToken cancellationToken = default);
}

public sealed class ServicioDeBalance(IConsultaDeBalance consulta, IBalanceRepository repositorio, TimeProvider reloj)
    : IServicioDeBalance
{
    public async Task<BalanceDelPeriodo> CalcularAsync(
        DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default)
    {
        (desde, hasta) = Ordenar(desde, hasta);
        var datos = await consulta.CalcularAsync(desde, hasta, cancellationToken);

        // P-08: la utilidad del periodo anterior se calcula, no se lee de un balance guardado.
        var (desdeAnterior, hastaAnterior) = PeriodoAnterior(desde, hasta);
        var anterior = await consulta.CalcularIndicadoresAsync(desdeAnterior, hastaAnterior, cancellationToken);

        return new BalanceDelPeriodo(
            desde,
            hasta,
            datos,
            desdeAnterior,
            hastaAnterior,
            anterior.UtilidadNeta.Valor,
            anterior.TieneMovimientos,
            await repositorio.ExisteAsync(desde, hasta, cancellationToken));
    }

    public async Task<Resultado> GuardarAsync(DateOnly desde, DateOnly hasta, CancellationToken cancellationToken = default)
    {
        (desde, hasta) = Ordenar(desde, hasta);
        if (await repositorio.ExisteAsync(desde, hasta, cancellationToken))
        {
            return Resultado.Fallo(
                "Ese periodo ya tiene un balance guardado. Si corrigió datos, elimine el guardado y guárdelo de nuevo.");
        }

        var indicadores = await consulta.CalcularIndicadoresAsync(desde, hasta, cancellationToken);
        var balance = BalanceGuardado.Crear(desde, hasta, indicadores, reloj.GetLocalNow().DateTime);
        if (!balance.EsExitoso)
        {
            return Resultado.Fallo(balance.Error!);
        }

        await repositorio.AgregarAsync(balance.Valor, cancellationToken);
        return Resultado.Exito();
    }

    public Task<IReadOnlyList<BalanceResumen>> ListarGuardadosAsync(CancellationToken cancellationToken = default) =>
        repositorio.ListarAsync(cancellationToken);

    public async Task<Resultado> EliminarGuardadoAsync(Guid id, CancellationToken cancellationToken = default) =>
        await repositorio.EliminarAsync(id, cancellationToken)
            ? Resultado.Exito()
            : Resultado.Fallo("Ese balance guardado ya no existe.");

    // Un mes completo se compara con el mes anterior completo y un año con el anterior; cualquier otro rango, con los
    // mismos días justo antes.
    public static (DateOnly Desde, DateOnly Hasta) PeriodoAnterior(DateOnly desde, DateOnly hasta)
    {
        bool empiezaElPrimero = desde.Day == 1;
        bool terminaElUltimo = hasta.AddDays(1).Day == 1;
        if (empiezaElPrimero && terminaElUltimo && desde.Month == 1 && hasta.Month == 12 && desde.Year == hasta.Year)
        {
            return (desde.AddYears(-1), hasta.AddYears(-1));
        }

        if (empiezaElPrimero && terminaElUltimo && desde.Year == hasta.Year && desde.Month == hasta.Month)
        {
            var inicioAnterior = desde.AddMonths(-1);
            return (inicioAnterior, desde.AddDays(-1));
        }

        int dias = hasta.DayNumber - desde.DayNumber + 1;
        return (desde.AddDays(-dias), desde.AddDays(-1));
    }

    private static (DateOnly, DateOnly) Ordenar(DateOnly desde, DateOnly hasta) =>
        desde <= hasta ? (desde, hasta) : (hasta, desde);
}
