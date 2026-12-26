using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ivranoq.Application.Ventas;
using Ivranoq.Desktop.Common;
using Ivranoq.Domain.Common;

namespace Ivranoq.Desktop.Ventas.Vender;

public sealed partial class CarritoViewModel : ObservableObject
{
    public event EventHandler? Cambio;

    public event EventHandler? CambioRechazado;

    // La venta que se cobra ya se armó: lo que se cambiara aquí se perdería con ella sin haberse vendido.
    [ObservableProperty]
    public partial bool Cobrando { get; set; }

    public ObservableCollection<LineaEnVenta> Lineas { get; } = [];

    public decimal Total => Lineas.Sum(l => l.Subtotal);

    partial void OnCobrandoChanged(bool value)
    {
        foreach (var linea in Lineas)
        {
            linea.Fija = value;
        }
    }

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
            linea.CambioRechazado += AlRechazarUnCambio;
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

    public void ActualizarProductos(IReadOnlyCollection<ProductoEnVitrina> vigentes)
    {
        foreach (var linea in Lineas)
        {
            linea.Fija = false;
            linea.Actualizar(vigentes.FirstOrDefault(p => p.Producto.Id == linea.Producto.Producto.Id));
            linea.Fija = Cobrando;
        }
    }

    public Resultado<IReadOnlyList<LineaVentaNueva>> LineasParaCobrar()
    {
        var mala = Lineas.FirstOrDefault(l => l.Error is not null);
        if (mala is not null)
        {
            return Resultado.Fallo<IReadOnlyList<LineaVentaNueva>>(
                TextoDeLinea.Senalar(mala.Producto.Producto.Nombre, mala.Error!));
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
        if (Cobrando)
        {
            CambioRechazado?.Invoke(this, EventArgs.Empty);
        }
        else if (linea is not null && Lineas.Remove(linea))
        {
            Soltar(linea);
            AvisarCambio();
        }
    }

    [RelayCommand]
    private void Vaciar()
    {
        foreach (var linea in Lineas)
        {
            Soltar(linea);
        }

        Lineas.Clear();
        AvisarCambio();
    }

    private void Soltar(LineaEnVenta linea)
    {
        linea.PropertyChanged -= AlCambiarUnaLinea;
        linea.CambioRechazado -= AlRechazarUnCambio;
    }

    private void AlRechazarUnCambio(object? sender, EventArgs e) => CambioRechazado?.Invoke(this, e);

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
