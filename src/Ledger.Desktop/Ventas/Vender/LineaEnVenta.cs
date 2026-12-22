using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;
using Ledger.Domain.Productos;

namespace Ledger.Desktop.Ventas.Vender;

// Un producto de la venta en curso. Cantidad y precio salen siempre de lo que está escrito: se cobra lo que se ve.
public sealed partial class LineaEnVenta : ObservableObject
{
    // Muy por encima de cualquier precio real; más allá, la cifra no cabría en la base.
    private const decimal PrecioMaximo = 999_999_999_999m;

    public LineaEnVenta(ProductoEnVitrina producto)
    {
        ArgumentNullException.ThrowIfNull(producto);
        Producto = producto;
        TextoPrecio = PrecioDeLista;
    }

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

    // 0 si lo escrito no es una cantidad.
    public int Cantidad =>
        int.TryParse(TextoCantidad, NumberStyles.Integer, CultureInfo.CurrentCulture, out int cantidad) && cantidad > 0
            ? cantidad
            : 0;

    // 0 si lo escrito no es un precio.
    public decimal Precio => LeerPrecio() ?? 0m;

    public decimal Subtotal => Precio * Cantidad;

    public bool PuedeSumar => Disponible && Cantidad < Producto.Producto.StockActual;

    public bool PuedeRestar => Cantidad > 1;

    // Lo que impide cobrar esta línea.
    public string? Error =>
        !Disponible ? "Ya no está disponible."
        : Producto.Agotado ? "Se agotó."
        : Cantidad == 0 ? "La cantidad debe ser un número entero mayor que cero."
        : Cantidad > Producto.Producto.StockActual ? $"Solo hay {Producto.Producto.StockActual}."
        : LeerPrecio() is null ? "Escriba el precio por unidad, por ejemplo 45.000, o déjelo vacío para usar el de la lista."
        : null;

    // Vender por debajo de lo que costó se permite, pero se dice.
    public string? Advertencia
    {
        get
        {
            var costo = Money.De(Producto.Producto.Costo);
            return LeerPrecio() is decimal precio && Ledger.Domain.Productos.Producto.EsPrecioMenorQueCosto(costo, Money.De(precio))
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

    // Lo escrito se conserva. El precio que nadie tocó es el de la lista, y la sigue si cambia.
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

    private void EscribirCantidad(int cantidad) => TextoCantidad = cantidad.ToString(CultureInfo.CurrentCulture);

    // En centavos, como se guarda: así el total de la pantalla es el que queda en la venta.
    private decimal? LeerPrecio()
    {
        if (string.IsNullOrWhiteSpace(TextoPrecio))
        {
            return Producto.Producto.PrecioVenta;
        }

        return FormatoMoneda.TryInterpretar(TextoPrecio, out decimal precio) && precio is >= 0 and <= PrecioMaximo
            ? Money.De(precio).Valor
            : null;
    }
}
