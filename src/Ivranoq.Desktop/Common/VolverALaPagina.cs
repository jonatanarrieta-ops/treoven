using System.Windows;
using System.Windows.Controls;

namespace Ivranoq.Desktop.Common;

public static class VolverALaPagina
{
    public static void Conectar(Page pagina, Func<Task> revisar)
    {
        ArgumentNullException.ThrowIfNull(pagina);
        ArgumentNullException.ThrowIfNull(revisar);

        Window? ventana = null;
        pagina.IsKeyboardFocusWithinChanged += async (_, _) => await revisar();
        pagina.Unloaded += (_, _) => Soltar();
        pagina.Loaded += (_, _) =>
        {
            Soltar();
            ventana = Window.GetWindow(pagina);
            ventana?.Activated += AlVolver;
        };

        void Soltar()
        {
            ventana?.Activated -= AlVolver;
            ventana = null;
        }

        async void AlVolver(object? sender, EventArgs e) => await revisar();
    }
}
