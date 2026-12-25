using System.Windows;

namespace Ledger.Desktop.Caja;

public partial class CajaAbierta
{
    public CajaAbierta() => InitializeComponent();

    public void Enfocar()
    {
        Lista.UpdateLayout();
        (Lista.ItemContainerGenerator.ContainerFromIndex(0) as UIElement ?? Lista).Focus();
    }
}
