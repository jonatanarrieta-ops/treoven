using Ledger.Application.Respaldos;
using Ledger.Desktop.Common;
using Microsoft.Extensions.Logging;

namespace Ledger.Desktop.Respaldos;

public sealed partial class RespaldoDelDia(
    IServicioDeRespaldos respaldos, IDialogos dialogos, ILogger<RespaldoDelDia> logger)
{
    private const string Titulo = "Respaldo de hoy";

    private const string ConDanos =
        "La revisión del respaldo de hoy encontró daños en la base de datos de Ledger.\n\n" +
        "Los respaldos anteriores se conservaron. Pida ayuda técnica antes de seguir registrando datos.";

    public async Task HacerAsync()
    {
        if (await CrearAsync() is { } aviso)
        {
            await dialogos.AvisarAsync(Titulo, aviso);
        }
    }

    private async Task<string?> CrearAsync()
    {
        try
        {
            var resultado = await Task.Run(() => respaldos.CrearAutomaticoSiFaltaAsync());
            if (!resultado.EsExitoso)
            {
                LogConDanos(logger);
                return ConDanos;
            }

            if (resultado.Valor)
            {
                LogCreado(logger);
            }

            return null;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            LogError(logger, ex);
            return "No se pudo hacer el respaldo de hoy. Revise que el computador tenga espacio.\n\n" +
                $"Los respaldos se guardan en:\n{respaldos.CarpetaPropia}";
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Respaldo automático del día creado")]
    private static partial void LogCreado(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "El respaldo automático del día no pasó la revisión de integridad; no se borró ninguno anterior")]
    private static partial void LogConDanos(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo crear el respaldo automático")]
    private static partial void LogError(ILogger logger, Exception excepcion);
}
