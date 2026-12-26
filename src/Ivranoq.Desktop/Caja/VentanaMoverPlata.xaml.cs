using System.Windows;
using System.Windows.Input;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Caja;

public partial class VentanaMoverPlata
{
    private readonly MoverPlataViewModel _viewModel;

    public VentanaMoverPlata(MoverPlataViewModel viewModel)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        CursorEnCampo.SeleccionarAlLlegarConTab(this);
        viewModel.CampoPorEnfocar += (_, campo) => CursorEnCampo.Llevar(campo == CampoDeMover.Motivo ? Motivo : Valor);
        viewModel.Registrada += (_, _) => Close();
        Loaded += (_, _) => Valor.Focus();

        Closing += (_, e) => e.Cancel = viewModel.Registrando;
    }

    public async Task<bool> MostrarAsync(decimal esperado)
    {
        await _viewModel.CargarAsync(esperado);
        Owner = System.Windows.Application.Current.MainWindow;
        ShowDialog();
        return _viewModel.SeRegistro;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        e.Handled |= e.Key == Key.Enter && e.IsRepeat;
    }

    // Con la lista de motivos desplegada, Esc la cierra a ella y no llega aquí.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && e.Key == Key.Escape)
        {
            e.Handled = true;
            Close();
        }
    }

    private void AlCancelar(object sender, RoutedEventArgs e) => Close();
}
