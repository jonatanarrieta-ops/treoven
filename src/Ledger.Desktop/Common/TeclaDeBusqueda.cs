using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Ledger.Desktop.Common;

// F2 lleva al buscador de la página mientras se ve.
public static class TeclaDeBusqueda
{
    // Se escucha en la ventana, que vive más que la página: hay que soltarla. Loaded puede repetirse sin un Unloaded.
    public static void Conectar(Page pagina, TextBox buscador)
    {
        ArgumentNullException.ThrowIfNull(pagina);
        ArgumentNullException.ThrowIfNull(buscador);

        Window? ventana = null;
        pagina.Loaded += (_, _) =>
        {
            Soltar();
            ventana = Window.GetWindow(pagina);
            if (ventana is not null)
            {
                ventana.PreviewKeyDown += AlPresionarTecla;
            }
        };
        pagina.Unloaded += (_, _) => Soltar();

        void Soltar()
        {
            if (ventana is not null)
            {
                ventana.PreviewKeyDown -= AlPresionarTecla;
                ventana = null;
            }
        }

        void AlPresionarTecla(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F2)
            {
                buscador.Focus();
                buscador.SelectAll();
                e.Handled = true;
            }
        }
    }
}
