using System.Windows.Input;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Caja;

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

        Closing += (_, e) => e.Cancel = viewModel.Abriendo;
        Closed += (_, _) => viewModel.AlCerrar();
    }

    public void Mostrar()
    {
        Owner = System.Windows.Application.Current.MainWindow;
        ShowDialog();
    }

    // Si sigue presionado el Enter con el que se cobró, no debe responder la pregunta.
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
