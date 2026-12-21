using Ledger.Desktop.Common;
using Ledger.Desktop.Inicio;

namespace Ledger.Desktop.Shell;

public partial class MainWindow
{
    public MainWindow(MainWindowViewModel viewModel, IServiceProvider servicios, IDialogos dialogos)
    {
        DataContext = viewModel;
        InitializeComponent();

        Navegacion.SetServiceProvider(servicios);
        Loaded += (_, _) => Navegacion.Navigate(typeof(InicioPage));
        ConfirmacionDeCierre.Activar(this, dialogos);
    }

    public void IrA(Type pagina) => Navegacion.Navigate(pagina);
}
