using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Ventas;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Ventas.Vender;

// Las líneas de la venta en curso.
public sealed partial class CarritoViewModel : ObservableObject
{
    public event EventHandler? Cambio;

    public ObservableCollection<LineaEnVenta> Lineas { get; } = [];

    public decimal Total => Lineas.Sum(l => l.Subtotal);

    // Una unidad más: en la línea que ya tiene ese producto o en una nueva.
    public Resultado Agregar(ProductoEnVitrina producto)
    {
        ArgumentNullException.ThrowIfNull(producto);

        string nombre = producto.Producto.Nombre;
        if (producto.Agotado)
        {
            return Resultado.Fallo($"\"{nombre}\" está agotado.");
        }

        var linea = Lineas.FirstOrDefault(l => l.Producto.Producto.Id == producto.Producto.Id);
        if (linea is null)
        {
            linea = new LineaEnVenta(producto);
            linea.PropertyChanged += AlCambiarUnaLinea;
            Lineas.Add(linea);
            AvisarCambio();
            return Resultado.Exito();
        }

        if (!linea.PuedeSumar)
        {
            return Resultado.Fallo(
                $"No hay suficiente stock de \"{nombre}\": hay {producto.Producto.StockActual} y en la venta ya van {linea.Cantidad}.");
        }

        linea.Sumar();
        return Resultado.Exito();
    }

    // Al volver a la pantalla pudieron cambiar el stock, los precios o los productos que se venden.
    public void ActualizarProductos(IReadOnlyCollection<ProductoEnVitrina> vigentes)
    {
        foreach (var linea in Lineas)
        {
            linea.Actualizar(vigentes.FirstOrDefault(p => p.Producto.Id == linea.Producto.Producto.Id));
        }
    }

    public Resultado<IReadOnlyList<LineaVentaNueva>> LineasParaCobrar()
    {
        var mala = Lineas.FirstOrDefault(l => l.Error is not null);
        if (mala is not null)
        {
            string error = mala.Error!;
            return Resultado.Fallo<IReadOnlyList<LineaVentaNueva>>(
                $"\"{mala.Producto.Producto.Nombre}\": {char.ToLowerInvariant(error[0])}{error[1..]}");
        }

        return Resultado.Exito<IReadOnlyList<LineaVentaNueva>>(
            [.. Lineas.Select(l => new LineaVentaNueva(l.Producto.Producto.Id, l.Cantidad, l.Precio))]);
    }

    [RelayCommand]
    private static void Sumar(LineaEnVenta? linea) => linea?.Sumar();

    [RelayCommand]
    private static void Restar(LineaEnVenta? linea) => linea?.Restar();

    [RelayCommand]
    private void Quitar(LineaEnVenta? linea)
    {
        if (linea is not null && Lineas.Remove(linea))
        {
            linea.PropertyChanged -= AlCambiarUnaLinea;
            AvisarCambio();
        }
    }

    [RelayCommand]
    private void Vaciar()
    {
        foreach (var linea in Lineas)
        {
            linea.PropertyChanged -= AlCambiarUnaLinea;
        }

        Lineas.Clear();
        AvisarCambio();
    }

    // Todo lo que cambia una línea cambia o vuelve a anunciar su subtotal.
    private void AlCambiarUnaLinea(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LineaEnVenta.Subtotal))
        {
            AvisarCambio();
        }
    }

    private void AvisarCambio()
    {
        OnPropertyChanged(nameof(Total));
        Cambio?.Invoke(this, EventArgs.Empty);
    }
}
