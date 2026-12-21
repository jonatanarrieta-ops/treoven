using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Inventario;
using Ledger.Desktop.Common;
using Ledger.Domain.Inventario;

namespace Ledger.Desktop.Inventario;

public sealed record FilaKardex(MovimientoDeKardex Movimiento)
{
    public string Tipo => Movimiento.Tipo switch
    {
        TipoMovimiento.StockInicial => "Stock inicial",
        TipoMovimiento.EntradaCompra => $"Compra N° {Movimiento.NumeroCompra}",
        TipoMovimiento.SalidaVenta => $"Venta N° {Movimiento.NumeroVenta}",
        TipoMovimiento.DevolucionAnulacionVenta => $"Venta N° {Movimiento.NumeroVenta} anulada",
        TipoMovimiento.ReversionAnulacionCompra => $"Compra N° {Movimiento.NumeroCompra} anulada",
        TipoMovimiento.AjustePositivo => "Ajuste (entra)",
        TipoMovimiento.AjusteNegativo => "Ajuste (sale)",
        TipoMovimiento.AjusteDeCosto => "Cambio de precio real",
        _ => Movimiento.Tipo.ToString(),
    };

    public int? Entrada => Movimiento.Cantidad > 0 ? Movimiento.Cantidad : null;

    public int? Salida => Movimiento.Cantidad < 0 ? -Movimiento.Cantidad : null;
}

public sealed partial class KardexViewModel(IServicioDeInventario servicio, IDialogos dialogos) : ObservableObject
{
    private const string ProductoNoExiste = "Ese producto ya no existe. La lista se va a actualizar.";

    private Guid _productoId;

    public static IReadOnlyList<string> MotivosSugeridos { get; } =
        ["Conteo físico", "Producto dañado", "Pérdida o robo", "Devolución de cliente", "Regalo o muestra"];

    public bool HuboCambios { get; private set; }

    public Aviso Aviso { get; } = new();

    public ObservableCollection<FilaKardex> Movimientos { get; } = [];

    [ObservableProperty]
    public partial string Producto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int StockActual { get; set; }

    [ObservableProperty]
    public partial DateTime? Desde { get; set; }

    [ObservableProperty]
    public partial DateTime? Hasta { get; set; }

    [ObservableProperty]
    public partial bool EsEntrada { get; set; } = true;

    [ObservableProperty]
    public partial string Cantidad { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Motivo { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SinMovimientos))]
    public partial int CantidadDeMovimientos { get; set; }

    public bool SinMovimientos => CantidadDeMovimientos == 0;

    // Devuelve false si el producto ya no existe.
    public async Task<bool> CargarAsync(Guid productoId)
    {
        _productoId = productoId;
        return await ConsultarAsync();
    }

    [RelayCommand]
    private async Task FiltrarAsync() => await ConsultarAsync();

    [RelayCommand]
    private async Task QuitarFiltroAsync()
    {
        Desde = null;
        Hasta = null;
        await ConsultarAsync();
    }

    [RelayCommand]
    private async Task AjustarAsync()
    {
        if (!int.TryParse(Cantidad.Trim(), out int unidades) || unidades <= 0)
        {
            Aviso.MostrarError("Escriba la cantidad de unidades como un número entero mayor que cero.");
            return;
        }

        var resultado = await servicio.AjustarAsync(_productoId, EsEntrada ? unidades : -unidades, Motivo);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        HuboCambios = true;
        Cantidad = string.Empty;
        Motivo = string.Empty;
        await ConsultarAsync();
        Aviso.MostrarExito($"Ajuste registrado. Stock actual: {StockActual}.");
    }

    private async Task<bool> ConsultarAsync()
    {
        var kardex = await servicio.ConsultarKardexAsync(_productoId, ADia(Desde), ADia(Hasta));
        if (kardex is null)
        {
            await dialogos.AvisarAsync("Movimientos de inventario", ProductoNoExiste);
            return false;
        }

        Producto = kardex.Codigo is null ? kardex.Nombre : $"{kardex.Nombre} ({kardex.Codigo})";
        StockActual = kardex.StockActual;
        Movimientos.Clear();
        foreach (var movimiento in kardex.Movimientos)
        {
            Movimientos.Add(new FilaKardex(movimiento));
        }

        CantidadDeMovimientos = Movimientos.Count;
        return true;
    }

    private static DateOnly? ADia(DateTime? fecha) => fecha is DateTime f ? DateOnly.FromDateTime(f) : null;
}
