using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Compras;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Compras;

public sealed record OpcionProducto(Guid Id, string Texto, decimal Costo);

public sealed record LineaEditable(Guid ProductoId, string Producto, int Cantidad, decimal CostoUnitario)
{
    public decimal Subtotal => CostoUnitario * Cantidad;
}

public sealed partial class NuevaCompraViewModel(
    IServicioDeCompras compras, IServicioDeProductos productos, TimeProvider reloj) : ObservableObject
{
    public event EventHandler<bool>? CerrarSolicitado;

    public Aviso Aviso { get; } = new();

    public ObservableCollection<string> Proveedores { get; } = [];

    public ObservableCollection<OpcionProducto> Productos { get; } = [];

    public ObservableCollection<LineaEditable> Lineas { get; } = [];

    [ObservableProperty]
    public partial string Proveedor { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Contacto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTime? Fecha { get; set; }

    [ObservableProperty]
    public partial string Nota { get; set; } = string.Empty;

    [ObservableProperty]
    public partial OpcionProducto? ProductoSeleccionado { get; set; }

    [ObservableProperty]
    public partial string Cantidad { get; set; } = "1";

    [ObservableProperty]
    public partial string Costo { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Total))]
    public partial string Cargos { get; set; } = "0";

    public string Subtotal => FormatoMoneda.Formatear(Lineas.Sum(l => l.Subtotal));

    public string Total => FormatoMoneda.Formatear(
        Lineas.Sum(l => l.Subtotal) + (FormatoMoneda.TryInterpretar(Cargos, out decimal cargos) ? cargos : 0m));

    public bool SinLineas => Lineas.Count == 0;

    public async Task CargarAsync()
    {
        Fecha = reloj.GetLocalNow().Date;

        foreach (var proveedor in await compras.ListarProveedoresAsync())
        {
            Proveedores.Add(proveedor.Nombre);
        }

        foreach (var producto in await productos.BuscarAsync(new FiltroProductos()))
        {
            string texto = producto.Codigo is null ? producto.Nombre : $"{producto.Nombre} ({producto.Codigo})";
            Productos.Add(new OpcionProducto(producto.Id, texto, producto.Costo));
        }
    }

    // Se propone el precio real actual; lo normal es que la dueña lo cambie por el del pedido.
    partial void OnProductoSeleccionadoChanged(OpcionProducto? value)
    {
        if (value is not null)
        {
            Costo = FormatoMoneda.ParaEditar(value.Costo);
        }
    }

    [RelayCommand]
    private void AgregarLinea()
    {
        if (ProductoSeleccionado is not { } producto)
        {
            Aviso.MostrarError("Elija el producto que llegó.");
            return;
        }

        if (!int.TryParse(Cantidad.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out int cantidad) || cantidad <= 0)
        {
            Aviso.MostrarError("La cantidad debe ser un número entero mayor que cero.");
            return;
        }

        if (!FormatoMoneda.TryInterpretar(Costo, out decimal costo) || costo < 0)
        {
            Aviso.MostrarError("Escriba el precio de compra por unidad, por ejemplo 15.600.");
            return;
        }

        if (Lineas.Any(l => l.ProductoId == producto.Id))
        {
            Aviso.MostrarError("Ese producto ya está en la compra. Quítelo de la lista si quiere cambiarlo.");
            return;
        }

        Lineas.Add(new LineaEditable(producto.Id, producto.Texto, cantidad, costo));
        ProductoSeleccionado = null;
        Cantidad = "1";
        Costo = string.Empty;
        Aviso.Ocultar();
        AvisarCambioDeTotales();
    }

    [RelayCommand]
    private void QuitarLinea(LineaEditable? linea)
    {
        if (linea is not null && Lineas.Remove(linea))
        {
            AvisarCambioDeTotales();
        }
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (Fecha is not DateTime fecha)
        {
            Aviso.MostrarError("Elija la fecha de la compra.");
            return;
        }

        decimal cargos = 0m;
        if (!string.IsNullOrWhiteSpace(Cargos) && !FormatoMoneda.TryInterpretar(Cargos, out cargos))
        {
            Aviso.MostrarError("Escriba los cargos adicionales como un valor, por ejemplo 0 o 12.000.");
            return;
        }

        var datos = new NuevaCompra(
            Proveedor, Contacto, DateOnly.FromDateTime(fecha), Nota, cargos,
            [.. Lineas.Select(l => new LineaNueva(l.ProductoId, l.Cantidad, l.CostoUnitario))]);
        var resultado = await compras.RegistrarAsync(datos);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        CerrarSolicitado?.Invoke(this, true);
    }

    [RelayCommand]
    private void Cancelar() => CerrarSolicitado?.Invoke(this, false);

    private void AvisarCambioDeTotales()
    {
        OnPropertyChanged(nameof(Subtotal));
        OnPropertyChanged(nameof(Total));
        OnPropertyChanged(nameof(SinLineas));
    }
}
