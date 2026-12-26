using System.Windows;

namespace Treoven.Desktop.Common;

public static class ConfirmacionDeCierre
{
    private const string Pregunta = "¿Seguro que quiere cerrar el programa?";

    public static bool Omitir { get; set; }

    public static void Activar(
        Window ventana, IDialogos dialogos, Func<bool>? debePreguntar = null, Func<string?>? advertencia = null) =>
        Activar(
            ventana,
            () => !Omitir && debePreguntar?.Invoke() != false,
            () => dialogos.ConfirmarAsync(
                "Cerrar Treoven",
                advertencia?.Invoke() is { } aviso ? $"{aviso}\n\n{Pregunta}" : Pregunta,
                "Cerrar",
                conSonido: true));

    public static void Activar(Window ventana, Func<bool> debePreguntar, Func<Task<bool>> preguntar)
    {
        ArgumentNullException.ThrowIfNull(ventana);
        ArgumentNullException.ThrowIfNull(debePreguntar);
        ArgumentNullException.ThrowIfNull(preguntar);

        bool confirmado = false;
        bool preguntando = false;
        ventana.Closing += (_, e) =>
        {
            if (e.Cancel || confirmado || !debePreguntar())
            {
                return;
            }

            // WPF no deja cerrar mientras está cerrando. Se cancela este cierre y se pregunta cuando termina.
            e.Cancel = true;
            if (preguntando)
            {
                return;
            }

            preguntando = true;
            ventana.Dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    confirmado = await preguntar();
                }
                finally
                {
                    preguntando = false;
                }

                if (confirmado)
                {
                    ventana.Close();
                }
            });
        };
    }
}
