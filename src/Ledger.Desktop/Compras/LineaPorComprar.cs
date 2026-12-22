using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Compras;

// Un producto de la compra que se está registrando. Cantidad y costo salen siempre de lo que está escrito: se guarda lo que
// se ve.
public sealed partial class LineaPorComprar : ObservableObject
{
    // Un lector de barras con el cursor en la cantidad escribiría ahí el código: ninguna compra trae tantas unidades.
    private const int CantidadMaxima = 999_999;

    public LineaPorComprar(ProductoPorComprar producto)
    {
        ArgumentNullException.ThrowIfNull(producto);
        Producto = producto;

        // Con sus centavos, porque es lo que se va a guardar si nadie lo cambia.
        TextoCosto = FormatoMoneda.ParaEditar(producto.Producto.Costo);
    }

    public ProductoPorComprar Producto { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Cantidad), nameof(Subtotal), nameof(Error))]
    public partial string TextoCantidad { get; set; } = "1";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Costo), nameof(Subtotal), nameof(Error))]
    public partial string TextoCosto { get; set; }

    // 0 si lo escrito no es una cantidad.
    public int Cantidad => EsDemasiado ? 0 : TextoDeLinea.LeerCantidad(TextoCantidad);

    // 0 si lo escrito no es un costo.
    public decimal Costo => TextoDeLinea.LeerValor(TextoCosto) ?? 0m;

    // 0 si no se puede registrar por su tamaño.
    public decimal Subtotal => PasaDelTope ? 0m : Costo * Cantidad;

    // Lo que impide guardar esta línea. El costo 0 se acepta: es mercancía regalada.
    public string? Error =>
        EsDemasiado ? $"La cantidad no puede pasar de {CantidadMaxima:N0}."
        : Cantidad == 0 ? TextoDeLinea.CantidadMalEscrita
        : TextoDeLinea.LeerValor(TextoCosto) is null ? "Escriba el precio de compra por unidad, por ejemplo 15.600."
        : PasaDelTope ? "El valor es demasiado grande. Revise la cantidad y el precio de compra."
        : null;

    private bool PasaDelTope => Costo * Cantidad > Money.MaximoRegistrable.Valor;

    private bool EsDemasiado => TextoDeLinea.LeerCantidad(TextoCantidad) > CantidadMaxima;
}
