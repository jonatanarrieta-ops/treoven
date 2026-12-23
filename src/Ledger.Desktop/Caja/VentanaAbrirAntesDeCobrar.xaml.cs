using System.Windows.Input;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Caja;

public partial class VentanaAbrirAntesDeCobrar
{
    public VentanaAbrirAntesDeCobrar(AbrirAntesDeCobrarViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        DataContext = viewModel;
        InitializeComponent();
        CursorEnCampo.SeleccionarAlLlegarConTab(this);
        viewModel.BasePorCorregir += (_, _) => CursorEnCampo.Llevar(Base);
        viewModel.Decidida += (_, _) => Close();
        Loaded += (_, _) => CursorEnCampo.Llevar(Base);

        // A medio abrir no se cierra: al terminar se cierra sola, o dice por qué no se abrió la caja.
        Closing += (_, e) => e.Cancel = viewModel.Abriendo;
        Closed += (_, _) => viewModel.AlCerrar();
    }

    public void Mostrar()
    {
        Owner = System.Windows.Application.Current.MainWindow;
        ShowDialog();
    }

    // El Enter con el que se cobró, si sigue presionado, no responde la pregunta.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        e.Handled |= e.Key == Key.Enter && e.IsRepeat;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && e.Key == Key.Escape)
        {
            e.Handled = true;
            Close();
        }
    }
}
