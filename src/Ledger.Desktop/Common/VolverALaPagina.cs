using System.Windows;
using System.Windows.Controls;

namespace Ledger.Desktop.Common;

// Al volver a la ventana o a la página que se dejó abierta, esta revisa si lo que muestra ya es de otro día.
public static class VolverALaPagina
{
    // Se escucha en la ventana, que vive más que la página: hay que soltarla. Loaded puede repetirse sin un Unloaded.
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
