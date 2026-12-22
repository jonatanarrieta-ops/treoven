using Ledger.Desktop.Common;

namespace Ledger.Desktop.Seguridad;

public partial class VentanaAcceso
{
    public VentanaAcceso(VentanaAccesoViewModel viewModel, IDialogos dialogos)
    {
        DataContext = viewModel;
        InitializeComponent();
        viewModel.AccesoConcedido += (_, _) => DialogResult = true;
        ConfirmacionDeCierre.Activar(
            this, dialogos, () => DialogResult != true, () => viewModel.AdvertenciaAlCerrar);
    }

    // Devuelve false si se cerró sin entrar.
    public Task<bool> SolicitarAccesoAsync() => Task.FromResult(ShowDialog() == true);
}
