using System.Windows.Controls;

namespace Ivranoq.Desktop.Ventas.Lista;

public partial class FormularioDeAbono
{
    public FormularioDeAbono() => InitializeComponent();

    private void AlNoEntenderLaFecha(object? sender, DatePickerDateValidationErrorEventArgs e) =>
        ((DetalleVentaViewModel)DataContext).Formularios.Abono.AvisarFechaNoEntendida();
}
