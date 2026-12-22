using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ajustes;

public partial class SeccionListas
{
    private Guid? _marcada;

    public SeccionListas() => InitializeComponent();

    private void AlMarcar(object sender, RoutedEventArgs e) => _marcada = ((FilaDeLista)((CheckBox)sender).DataContext).Id;

    // Después de marcar, la lista se vuelve a leer y la casilla es otra: el foco pasa a la nueva. Se espera a que Windows
    // lo suelte de la que ya no está.
    private void AlAparecerUnaCasilla(object sender, RoutedEventArgs e)
    {
        var casilla = (CheckBox)sender;
        if (casilla.DataContext is FilaDeLista fila && fila.Id == _marcada)
        {
            _marcada = null;
            Dispatcher.InvokeAsync(() => FocoPerdido.En(this) && casilla.Focus(), DispatcherPriority.Background);
        }
    }
}
