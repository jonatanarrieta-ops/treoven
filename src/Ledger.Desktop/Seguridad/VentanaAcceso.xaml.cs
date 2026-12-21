using Ledger.Desktop.Common;

namespace Ledger.Desktop.Seguridad;

public partial class VentanaAcceso
{
    private readonly VentanaAccesoViewModel _viewModel;

    public VentanaAcceso(VentanaAccesoViewModel viewModel, IDialogos dialogos)
    {
        _viewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();
        viewModel.AccesoConcedido += (_, _) => DialogResult = true;
        ConfirmacionDeCierre.Activar(this, dialogos, () => DialogResult != true);
    }

    public async Task<bool> SolicitarAccesoAsync()
    {
        await _viewModel.InicializarAsync();
        return ShowDialog() == true;
    }
}
