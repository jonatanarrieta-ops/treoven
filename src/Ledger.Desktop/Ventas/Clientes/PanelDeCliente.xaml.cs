using System.Windows.Controls;

namespace Ledger.Desktop.Ventas.Clientes;

public partial class PanelDeCliente
{
    public PanelDeCliente() => InitializeComponent();

    public void EscribirElNombre() => Nombre.Focus();

    public void VolverArriba() => (Contenido.Template.FindName("Desplazamiento", Contenido) as ScrollViewer)?.ScrollToTop();

    // Las compras que no se ven se sueltan; el formulario no, para que conserve el cursor y lo que se está escribiendo.
    private void AlSoltarUnElemento(object sender, CleanUpVirtualizedItemEventArgs e) =>
        e.Cancel = e.UIElement == Formulario;
}
