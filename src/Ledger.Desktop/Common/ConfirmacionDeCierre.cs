using System.ComponentModel;
using System.Windows;

namespace Ledger.Desktop.Common;

// Pide confirmación antes de cerrar el programa con la X. El cierre se cancela mientras se pregunta y, si se
// confirma, la ventana se vuelve a cerrar sin preguntar.
public static class ConfirmacionDeCierre
{
    private const string Pregunta = "¿Seguro que quiere cerrar el programa?";

    // Para cierres que pide el propio programa, como reiniciar después de restaurar un respaldo.
    public static bool Omitir { get; set; }

    // Sin debePreguntar se pregunta siempre. La advertencia es lo que se perdería al cerrar en ese momento, si hay algo.
    public static void Activar(
        Window ventana, IDialogos dialogos, Func<bool>? debePreguntar = null, Func<string?>? advertencia = null)
    {
        bool confirmado = false;
        ventana.Closing += (_, e) =>
        {
            if (e.Cancel || Omitir || confirmado || debePreguntar?.Invoke() == false)
            {
                return;
            }

            // Se pregunta después de que termine este cierre cancelado: WPF no deja cerrar mientras está cerrando.
            e.Cancel = true;
            ventana.Dispatcher.BeginInvoke(async () =>
            {
                string mensaje = advertencia?.Invoke() is { } aviso ? $"{aviso}\n\n{Pregunta}" : Pregunta;
                if (await dialogos.ConfirmarAsync("Cerrar Ledger", mensaje, "Cerrar"))
                {
                    confirmado = true;
                    ventana.Close();
                }
            });
        };
    }
}
