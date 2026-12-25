namespace Ledger.Desktop.Caja;

public partial class PanelDelDia
{
    public PanelDelDia()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Zona.ScrollToTop();
    }
}
