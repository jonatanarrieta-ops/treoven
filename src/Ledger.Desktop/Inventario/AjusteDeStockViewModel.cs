using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Inventario;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Inventario;

// Corregir el stock de un producto: un conteo que no cuadra, algo dañado o perdido.
public sealed partial class AjusteDeStockViewModel(IServicioDeInventario servicio, TimeProvider reloj) : ObservableObject
{
    private readonly SegundoToque _segundoToque = new(reloj);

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

    [RelayCommand]
    private async Task RegistrarAsync()
    {
        if (_segundoToque.PuedeSer && Cantidad.Length == 0 && Motivo.Length == 0)
        {
            return;
        }

        int unidades = TextoDeLinea.LeerCantidad(Cantidad);
        if (unidades is 0 or > TextoDeLinea.CantidadMaxima)
        {
            Aviso.MostrarError(unidades == 0
                ? "Escriba la cantidad de unidades como un número entero mayor que cero."
                : TextoDeLinea.CantidadDeMas);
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
        _segundoToque.AnotarGuardado();
        Aviso.MostrarExito("Ajuste registrado.");
        Registrado?.Invoke(this, EventArgs.Empty);
    }
}
