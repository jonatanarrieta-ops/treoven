using Treoven.Desktop.Common;

namespace Treoven.Desktop.Seguridad;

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

    public Task<bool> SolicitarAccesoAsync() => Task.FromResult(ShowDialog() == true);
}
