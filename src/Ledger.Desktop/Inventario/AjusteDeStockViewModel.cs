using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Inventario;
using Ledger.Desktop.Common;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Inventario;

// Corregir el stock de un producto: un conteo que no cuadra, algo dañado o perdido.
public sealed partial class AjusteDeStockViewModel(IServicioDeInventario servicio) : ObservableObject
{
    public static IReadOnlyList<string> MotivosSugeridos { get; } =
        ["Conteo físico", "Producto dañado", "Pérdida o robo", "Devolución de cliente", "Regalo o muestra"];

    public event EventHandler? Registrado;

    public Guid ProductoId { get; set; }

    public Aviso Aviso { get; } = new();

    [ObservableProperty]
    public partial bool EsEntrada { get; set; } = true;

    [ObservableProperty]
    public partial string Cantidad { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Motivo { get; set; } = string.Empty;

    // El segundo toque de un doble clic llega con el ajuste ya guardado y el formulario vacío.
    private bool YaSeRegistro =>
        Aviso is { EstaVisible: true, Severidad: InfoBarSeverity.Success } && Cantidad.Length == 0 && Motivo.Length == 0;

    [RelayCommand]
    private async Task RegistrarAsync()
    {
        if (YaSeRegistro)
        {
            return;
        }

        if (!int.TryParse(Cantidad.Trim(), out int unidades) || unidades <= 0)
        {
            Aviso.MostrarError("Escriba la cantidad de unidades como un número entero mayor que cero.");
            return;
        }

        var resultado = await servicio.AjustarAsync(ProductoId, EsEntrada ? unidades : -unidades, Motivo);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        Cantidad = string.Empty;
        Motivo = string.Empty;
        Aviso.MostrarExito("Ajuste registrado.");
        Registrado?.Invoke(this, EventArgs.Empty);
    }
}
