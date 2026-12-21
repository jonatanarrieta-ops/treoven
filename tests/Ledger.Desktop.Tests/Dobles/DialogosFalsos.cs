using Ledger.Desktop.Common;

namespace Ledger.Desktop.Tests.Dobles;

internal sealed class DialogosFalsos : IDialogos
{
    public string? Archivo { get; set; }

    public bool Confirmar { get; set; } = true;

    // Lo que "escribe" quien usa el programa cuando se le pide un texto; null = cancela.
    public string? TextoEscrito { get; set; }

    public string? ContrasenaEscrita { get; set; }

    public string? Carpeta { get; set; }

    public int Preguntas { get; private set; }

    public string? UltimoMensaje { get; private set; }

    public string? UltimoAviso { get; private set; }

    public string? ElegirImagen() => Archivo;

    public Task<bool> ConfirmarAsync(string titulo, string mensaje, string textoAceptar)
    {
        Preguntas++;
        UltimoMensaje = mensaje;
        return Task.FromResult(Confirmar);
    }

    public Task AvisarAsync(string titulo, string mensaje)
    {
        UltimoAviso = mensaje;
        return Task.CompletedTask;
    }

    public Task<string?> PedirTextoAsync(string titulo, string mensaje, string textoAceptar)
    {
        Preguntas++;
        UltimoMensaje = mensaje;
        return Task.FromResult(TextoEscrito);
    }

    public Task<string?> PedirContrasenaAsync(string titulo, string mensaje, string textoAceptar)
    {
        Preguntas++;
        return Task.FromResult(ContrasenaEscrita);
    }

    public string? ElegirCarpeta(string titulo) => Carpeta;

    public string? ElegirRespaldo() => Archivo;
}
