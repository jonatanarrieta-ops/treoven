using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Ventas.Lista;

public partial class VentasPage
{
    public VentasPage(VentasViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
        ElegidaALaVista.Conectar(Lista);
        TeclaDeBusqueda.Conectar(this, Buscador);
        VolverALaPagina.Conectar(this, () =>
        {
            viewModel.Detalle.Formularios.Abono.ProponerLaFechaDeHoy();
            return Task.CompletedTask;
        });
        Loaded += async (_, _) => await viewModel.CargarAsync();
    }
}
