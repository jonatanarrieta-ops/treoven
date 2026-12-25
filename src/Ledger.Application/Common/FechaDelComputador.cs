namespace Ledger.Application.Common;

public interface IConsultaDelUltimoRegistro
{
    // Es el momento en que se anotó, no la fecha que la persona le puso a una compra o un gasto.
    Task<DateTime?> LeerAsync(CancellationToken cancellationToken = default);
}

public static class FechaDelComputador
{
    // Ni unas vacaciones largas pasan de dos meses sin anotar nada.
    private static readonly TimeSpan AusenciaCreible = TimeSpan.FromDays(60);

    public static bool EsDudosa(DateTime ahora, DateTime ultimoRegistro) =>
        ahora < ultimoRegistro || ahora - ultimoRegistro > AusenciaCreible;
}
