using System.Windows.Controls;

namespace Treoven.Desktop.Ventas.Lista;

public partial class FormularioDeCorreccion
{
    public FormularioDeCorreccion() => InitializeComponent();

    private void AlNoEntenderLaFecha(object? sender, DatePickerDateValidationErrorEventArgs e) =>
        ((DetalleVentaViewModel)DataContext).Formularios.Correccion.AvisarFechaNoEntendida();
}
