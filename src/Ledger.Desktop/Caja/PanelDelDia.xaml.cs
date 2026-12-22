namespace Ledger.Desktop.Caja;

// La cuenta de un día, solo para leer. Su DataContext es un CuentaDelDia.
public partial class PanelDelDia
{
    public PanelDelDia()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Zona.ScrollToTop();
    }
}
