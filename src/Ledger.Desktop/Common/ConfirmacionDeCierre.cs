using System.Windows;

namespace Ledger.Desktop.Common;

// Pide confirmación antes de cerrar una ventana con la X. El cierre se cancela mientras se pregunta y, si se confirma, la
// ventana se vuelve a cerrar sin preguntar.
public static class ConfirmacionDeCierre
{
    private const string Pregunta = "¿Seguro que quiere cerrar el programa?";

    // Para cierres que pide el propio programa, como reiniciar después de restaurar un respaldo.
    public static bool Omitir { get; set; }

    // Al cerrar el programa. Sin debePreguntar se pregunta siempre. La advertencia es lo que se perdería al cerrar en ese
    // momento, si hay algo.
    public static void Activar(
        Window ventana, IDialogos dialogos, Func<bool>? debePreguntar = null, Func<string?>? advertencia = null) =>
        Activar(
            ventana,
            () => !Omitir && debePreguntar?.Invoke() != false,
            () => dialogos.ConfirmarAsync(
                "Cerrar Ledger", advertencia?.Invoke() is { } aviso ? $"{aviso}\n\n{Pregunta}" : Pregunta, "Cerrar"));

    // Al cerrar cualquier otra ventana, con su propia pregunta.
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

            // Se pregunta después de que termine este cierre cancelado: WPF no deja cerrar mientras está cerrando.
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
