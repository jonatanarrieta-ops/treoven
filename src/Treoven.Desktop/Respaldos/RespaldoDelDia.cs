using Treoven.Application.Respaldos;
using Treoven.Desktop.Common;
using Treoven.Desktop.Shell;
using Microsoft.Extensions.Logging;

namespace Treoven.Desktop.Respaldos;

public sealed partial class RespaldoDelDia(
    IServicioDeRespaldos respaldos,
    IDialogos dialogos,
    BloqueoDelPrograma bloqueo,
    TimeProvider reloj,
    ILogger<RespaldoDelDia> logger)
{
    private const string Titulo = "Respaldo de hoy";

    private const string ConDanos =
        "La revisión del respaldo de hoy encontró daños en la base de datos de Ivranoq.\n\n" +
        "Los respaldos anteriores se conservaron. Pida ayuda técnica antes de seguir registrando datos.";

    private DateOnly? _ultimoDia;
    private bool _haciendo;
    private string? _enPantalla;
    private string? _pendiente;

    // Un día que falla no se reintenta, para no repetir el aviso a cada rato.
    public async Task HacerSiCambioElDiaAsync()
    {
        var hoy = DateOnly.FromDateTime(reloj.GetLocalNow().DateTime);
        if (_haciendo || bloqueo.EstaActivo || hoy == _ultimoDia)
        {
            return;
        }

        (_haciendo, _ultimoDia) = (true, hoy);
        string? aviso;
        try
        {
            aviso = await CrearAsync();
        }
        finally
        {
            _haciendo = false;
        }

        if (aviso is not null)
        {
            await AvisarAsync(aviso);
        }
    }

    // Si el computador pasa varios días solo, los avisos se amontonarían: queda uno en pantalla y, si es distinto, el último.
    private async Task AvisarAsync(string aviso)
    {
        if (_enPantalla is not null)
        {
            _pendiente = aviso == _enPantalla ? _pendiente : aviso;
            return;
        }

        try
        {
            for (string? siguiente = aviso; siguiente is not null; siguiente = _pendiente)
            {
                (_enPantalla, _pendiente) = (siguiente, null);
                await dialogos.AvisarAsync(Titulo, siguiente);
            }
        }
        finally
        {
            _enPantalla = null;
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

    [LoggerMessage(Level = LogLevel.Error, Message = "El respaldo automático del día no pasó la revisión de integridad y se descartó; no se borró ninguno anterior")]
    private static partial void LogConDanos(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo crear el respaldo automático")]
    private static partial void LogError(ILogger logger, Exception excepcion);
}
