using System.Windows;

namespace Ledger.Desktop.Caja;

// La cuenta del cajón y lo que lo movió hoy. Su DataContext es un CajaViewModel.
public partial class CajaAbierta
{
    public CajaAbierta() => InitializeComponent();

    // El foco va a lo más reciente, que está arriba.
    public void Enfocar()
    {
        Lista.UpdateLayout();
        (Lista.ItemContainerGenerator.ContainerFromIndex(0) as UIElement ?? Lista).Focus();
    }
}
