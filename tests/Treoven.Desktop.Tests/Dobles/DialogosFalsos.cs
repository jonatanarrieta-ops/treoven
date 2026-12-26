using Treoven.Desktop.Common;

namespace Treoven.Desktop.Tests.Dobles;

internal sealed class DialogosFalsos : IDialogos
{
    public string? Archivo { get; set; }

    public bool Confirmar { get; set; } = true;

    public string? TextoEscrito { get; set; }

    public string? ContrasenaEscrita { get; set; }

    public string? Carpeta { get; set; }

    public Action? AlPreguntar { get; set; }

    public int Preguntas { get; private set; }

    public int PreguntasConSonido { get; private set; }

    public int Avisos { get; private set; }

    // Mientras no se complete, la pregunta o el aviso sigue en pantalla.
    public Task Respuesta { get; set; } = Task.CompletedTask;

    public string? UltimoMensaje { get; private set; }

    public string? UltimoAviso { get; private set; }

    public string? ElegirImagen() => Archivo;

    public async Task<bool> ConfirmarAsync(
        string titulo, string mensaje, string textoAceptar, string textoCancelar = "Cancelar", bool conSonido = false)
    {
        Preguntas++;
        PreguntasConSonido += conSonido ? 1 : 0;
        UltimoMensaje = mensaje;
        AlPreguntar?.Invoke();
        await Respuesta;
        return Confirmar;
    }

    public Task AvisarAsync(string titulo, string mensaje)
    {
        UltimoAviso = mensaje;
        Avisos++;
        return Respuesta;
    }

    public Task<string?> PedirTextoAsync(string titulo, string mensaje, string textoAceptar)
    {
        Preguntas++;
        UltimoMensaje = mensaje;
        AlPreguntar?.Invoke();
        return Task.FromResult(TextoEscrito);
    }

    public Task<string?> PedirContrasenaAsync(string titulo, string mensaje, string textoAceptar)
    {
        Preguntas++;
        return Task.FromResult(ContrasenaEscrita);
    }

    public string? ElegirCarpeta(string titulo) => Carpeta;

    public string? ElegirRespaldo() => Archivo;

    public List<string> NombresSugeridos { get; } = [];

    public string? ElegirDondeGuardar(string titulo, string nombreSugerido, string filtro)
    {
        NombresSugeridos.Add(nombreSugerido);
        return Archivo;
    }
}
