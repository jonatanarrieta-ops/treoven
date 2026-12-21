using System.ComponentModel;
using System.Windows;

namespace Ledger.Desktop.Common;

// Pide confirmación antes de cerrar el programa con la X. El cierre se cancela mientras se pregunta y, si la dueña
// confirma, la ventana se vuelve a cerrar sin preguntar.
public static class ConfirmacionDeCierre
{
    // Para cierres que pide el propio programa, como reiniciar después de restaurar un respaldo.
    public static bool Omitir { get; set; }

    public static void Activar(Window ventana, IDialogos dialogos, Func<bool> debePreguntar)
    {
        bool confirmado = false;
        ventana.Closing += (_, e) =>
        {
            if (Omitir || confirmado || !debePreguntar())
            {
                return;
            }

            // Se pregunta después de que termine este cierre cancelado: WPF no deja cerrar mientras está cerrando.
            e.Cancel = true;
            ventana.Dispatcher.BeginInvoke(async () =>
            {
                if (await dialogos.ConfirmarAsync("Cerrar Ledger", "¿Seguro que quiere cerrar el programa?", "Cerrar"))
                {
                    confirmado = true;
                    ventana.Close();
                }
            });
        };
    }

    public static void Activar(Window ventana, IDialogos dialogos) => Activar(ventana, dialogos, () => true);
}
