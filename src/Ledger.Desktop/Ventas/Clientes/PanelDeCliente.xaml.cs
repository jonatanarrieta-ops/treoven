namespace Ledger.Desktop.Ventas.Clientes;

public partial class PanelDeCliente
{
    public PanelDeCliente() => InitializeComponent();

    public void EscribirElNombre() => Nombre.Focus();

    public void VolverArriba() => Desplazamiento.ScrollToTop();
}
