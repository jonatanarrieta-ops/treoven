using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Ivranoq.Desktop.Common;
using Ivranoq.Domain.Common;

namespace Ivranoq.Desktop.Ventas.Vender;

public sealed partial class LineaEnVenta : ObservableObject
{
    public LineaEnVenta(ProductoEnVitrina producto)
    {
        ArgumentNullException.ThrowIfNull(producto);
        Producto = producto;
        TextoPrecio = PrecioDeLista;
    }

    public event EventHandler? CambioRechazado;

    // Lo que se escriba en la cantidad o el precio se devuelve.
    internal bool Fija { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(PrecioDeLista), nameof(Precio), nameof(Subtotal), nameof(Error), nameof(Advertencia), nameof(PuedeSumar))]
    public partial ProductoEnVitrina Producto { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Subtotal), nameof(Error), nameof(PuedeSumar))]
    public partial bool Disponible { get; private set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Cantidad), nameof(Subtotal), nameof(Error), nameof(PuedeSumar), nameof(PuedeRestar))]
    public partial string TextoCantidad { get; set; } = "1";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Precio), nameof(Subtotal), nameof(Error), nameof(Advertencia))]
    public partial string TextoPrecio { get; set; } = string.Empty;

    public string PrecioDeLista => FormatoMoneda.ParaEditar(Producto.Producto.PrecioVenta);

    public int Cantidad => TextoDeLinea.LeerCantidad(TextoCantidad);

    public decimal Precio => LeerPrecio() ?? 0m;

    public decimal Subtotal => Precio * Cantidad;

    public bool PuedeSumar => Disponible && Cantidad < Producto.Producto.StockActual;

    public bool PuedeRestar => Cantidad > 1;

    public string? Error =>
        !Disponible ? "Ya no está disponible."
        : Producto.Agotado ? "Se agotó."
        : Cantidad == 0 ? TextoDeLinea.CantidadMalEscrita
        : Cantidad > Producto.Producto.StockActual ? $"Solo hay {Producto.Producto.StockActual}."
        : LeerPrecio() is null ? "Escriba el precio por unidad, por ejemplo 45.000, o déjelo vacío para usar el de la lista."
        : null;

    public string? Advertencia
    {
        get
        {
            var costo = Money.De(Producto.Producto.Costo);
            return LeerPrecio() is decimal precio && Ivranoq.Domain.Productos.Producto.EsPrecioMenorQueCosto(costo, Money.De(precio))
                ? $"Por debajo de su precio real ({FormatoMoneda.Formatear(costo.Valor)})."
                : null;
        }
    }

    internal void Sumar()
    {
        if (PuedeSumar)
        {
            EscribirCantidad(Cantidad + 1);
        }
    }

    internal void Restar()
    {
        if (PuedeRestar)
        {
            EscribirCantidad(Cantidad - 1);
        }
    }

    internal void Actualizar(ProductoEnVitrina? vigente)
    {
        Disponible = vigente is not null;
        if (vigente is null)
        {
            return;
        }

        bool esElDeLista = TextoPrecio == PrecioDeLista;
        Producto = vigente;
        if (esElDeLista)
        {
            TextoPrecio = PrecioDeLista;
        }
    }

    partial void OnTextoCantidadChanged(string oldValue, string newValue) => DevolverSiEstaFija(() => TextoCantidad = oldValue);

    partial void OnTextoPrecioChanged(string oldValue, string newValue) => DevolverSiEstaFija(() => TextoPrecio = oldValue);

    private void DevolverSiEstaFija(Action devolver)
    {
        if (Fija)
        {
            Fija = false;
            devolver();
            Fija = true;
            CambioRechazado?.Invoke(this, EventArgs.Empty);
        }
    }

    private void EscribirCantidad(int cantidad) => TextoCantidad = cantidad.ToString(CultureInfo.CurrentCulture);

    private decimal? LeerPrecio() =>
        string.IsNullOrWhiteSpace(TextoPrecio) ? Producto.Producto.PrecioVenta : TextoDeLinea.LeerValor(TextoPrecio);
}
