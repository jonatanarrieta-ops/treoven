using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Compras;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Compras;

public sealed partial class DetalleCompraViewModel(IServicioDeCompras compras, IDialogos dialogos) : ObservableObject
{
    private Guid _id;

    public bool HuboCambios { get; private set; }

    public Aviso Aviso { get; } = new();

    public ObservableCollection<LineaDetalle> Lineas { get; } = [];

    [ObservableProperty]
    public partial string Titulo { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Proveedor { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Fecha { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? Nota { get; set; }

    [ObservableProperty]
    public partial decimal Subtotal { get; set; }

    [ObservableProperty]
    public partial decimal CargosAdicionales { get; set; }

    [ObservableProperty]
    public partial decimal Total { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PuedeAnularse))]
    public partial bool Anulada { get; set; }

    [ObservableProperty]
    public partial string EstadoAnulacion { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string MotivoAnulacion { get; set; } = string.Empty;

    public bool PuedeAnularse => !Anulada;

    // Devuelve false si la compra ya no existe.
    public async Task<bool> CargarAsync(Guid id)
    {
        _id = id;
        var compra = await compras.ObtenerAsync(id);
        if (compra is null)
        {
            await dialogos.AvisarAsync("Compra", "Esa compra ya no existe. La lista se va a actualizar.");
            return false;
        }

        Titulo = $"Compra N° {compra.Numero}";
        Proveedor = compra.Contacto is null ? compra.Proveedor : $"{compra.Proveedor} · {compra.Contacto}";
        Fecha = compra.Fecha.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.CurrentCulture);
        Nota = compra.Nota;
        Subtotal = compra.Subtotal;
        CargosAdicionales = compra.CargosAdicionales;
        Total = compra.Total;
        Anulada = compra.Anulada;
        EstadoAnulacion = compra.Anulada
            ? $"Anulada el {compra.FechaAnulacion:dd/MM/yyyy}. Motivo: {compra.MotivoAnulacion}"
            : string.Empty;

        Lineas.Clear();
        foreach (var linea in compra.Lineas)
        {
            Lineas.Add(linea);
        }

        return true;
    }

    [RelayCommand]
    private async Task AnularAsync()
    {
        if (string.IsNullOrWhiteSpace(MotivoAnulacion))
        {
            Aviso.MostrarError("Escriba el motivo de la anulación.");
            return;
        }

        if (!await dialogos.ConfirmarAsync(
                "Anular compra",
                $"¿Anular la {Titulo}? Las unidades que entraron saldrán del stock. No se puede deshacer.",
                "Anular"))
        {
            return;
        }

        var resultado = await compras.AnularAsync(_id, MotivoAnulacion);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        HuboCambios = true;
        MotivoAnulacion = string.Empty;
        await CargarAsync(_id);
        Aviso.MostrarExito("Compra anulada. El stock se actualizó.");
    }
}
