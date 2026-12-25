using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Compras;

public sealed partial class LineaPorComprar : ObservableObject
{
    public LineaPorComprar(ProductoPorComprar producto)
    {
        ArgumentNullException.ThrowIfNull(producto);
        Producto = producto;

        // Con sus centavos, porque es lo que se guarda si nadie lo cambia.
        TextoCosto = FormatoMoneda.ParaEditar(producto.Producto.Costo);
    }

    public ProductoPorComprar Producto { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Cantidad), nameof(Subtotal), nameof(Error))]
    public partial string TextoCantidad { get; set; } = "1";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Costo), nameof(Subtotal), nameof(Error))]
    public partial string TextoCosto { get; set; }

    public int Cantidad => EsDemasiado ? 0 : TextoDeLinea.LeerCantidad(TextoCantidad);

    public decimal Costo => TextoDeLinea.LeerValor(TextoCosto) ?? 0m;

    public decimal Subtotal => PasaDelTope ? 0m : Costo * Cantidad;

    // El costo 0 se acepta porque es mercancía regalada.
    public string? Error =>
        EsDemasiado ? TextoDeLinea.CantidadDeMas
        : Cantidad == 0 ? TextoDeLinea.CantidadMalEscrita
        : TextoDeLinea.LeerValor(TextoCosto) is null ? "Escriba el precio de compra por unidad, por ejemplo 15.600."
        : PasaDelTope ? "El valor es demasiado grande. Revise la cantidad y el precio de compra."
        : null;

    private bool PasaDelTope => Costo * Cantidad > Money.MaximoRegistrable.Valor;

    private bool EsDemasiado => TextoDeLinea.LeerCantidad(TextoCantidad) > TextoDeLinea.CantidadMaxima;
}
