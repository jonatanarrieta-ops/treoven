namespace Treoven.Application.Common;

public interface IConsultaDelUltimoRegistro
{
    // Es el momento en que se anotó, no la fecha que la persona le puso a una compra o un gasto.
    Task<DateTime?> LeerAsync(CancellationToken cancellationToken = default);
}

public static class FechaDelComputador
{
    // Windows corrige solo unos minutos cuando el reloj se adelanta.
    private static readonly TimeSpan AjusteDelReloj = TimeSpan.FromMinutes(10);

    // Ni unas vacaciones largas pasan de dos meses sin anotar nada.
    private static readonly TimeSpan AusenciaCreible = TimeSpan.FromDays(60);

    public static bool EsDudosa(DateTime ahora, DateTime ultimoRegistro) =>
        ultimoRegistro - ahora > AjusteDelReloj || ahora - ultimoRegistro > AusenciaCreible;
}
