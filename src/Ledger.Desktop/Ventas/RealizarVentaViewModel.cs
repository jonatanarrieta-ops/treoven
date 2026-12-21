using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Ventas;

public sealed record ProductoVendible(ProductoResumen Producto, string? RutaMiniatura, string? RutaImagen)
{
    public bool SinStock => Producto.StockActual <= 0;
}

public sealed record LineaCarrito(Guid ProductoId, string Producto, int Cantidad, decimal PrecioUnitario, decimal Costo)
{
    public decimal Subtotal => PrecioUnitario * Cantidad;
}

public sealed partial class RealizarVentaViewModel(
    IServicioDeVentas ventas, IServicioDeProductos productos, IAlmacenDeImagenes imagenes) : ObservableObject
{
    private static readonly OpcionDeLista TodasLasCategorias = new(Guid.Empty, "Todas las categorías");

    private List<ProductoVendible> _todos = [];

    public event EventHandler? VentaRegistrada;

    public Aviso Aviso { get; } = new();

    public ObservableCollection<ProductoVendible> Productos { get; } = [];

    public ObservableCollection<OpcionDeLista> Categorias { get; } = [];

    public ObservableCollection<LineaCarrito> Lineas { get; } = [];

    public ObservableCollection<CanalResumen> Canales { get; } = [];

    public ObservableCollection<OpcionDeLista> MetodosPago { get; } = [];

    public ObservableCollection<ClienteResumen> Clientes { get; } = [];

    [ObservableProperty]
    public partial string Texto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial OpcionDeLista? CategoriaSeleccionada { get; set; }

    [ObservableProperty]
    public partial ProductoVendible? ProductoSeleccionado { get; set; }

    [ObservableProperty]
    public partial string Cantidad { get; set; } = "1";

    // Vacío = se cobra el precio de venta del producto (el "Precio (opcional)" del sistema viejo).
    [ObservableProperty]
    public partial string Precio { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Cliente { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Contacto { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Saldo), nameof(TextoMetodo))]
    public partial bool EsCredito { get; set; }

    [ObservableProperty]
    public partial CanalResumen? CanalSeleccionado { get; set; }

    [ObservableProperty]
    public partial OpcionDeLista? MetodoSeleccionado { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ComisionValor), nameof(Neto))]
    public partial bool AplicarComision { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ComisionValor), nameof(Neto))]
    public partial string Comision { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Saldo))]
    public partial string Abono { get; set; } = "0";

    public bool SinLineas => Lineas.Count == 0;

    public string TextoMetodo => EsCredito ? "Método del abono" : "Método de pago";

    public string Bruto => FormatoMoneda.Formatear(CalcularBruto());

    public string ComisionValor => FormatoMoneda.Formatear(CalcularComision());

    public string Neto => FormatoMoneda.Formatear(CalcularBruto() - CalcularComision());

    public string Saldo => FormatoMoneda.Formatear(
        Math.Max(0m, CalcularBruto() - (FormatoMoneda.TryInterpretar(Abono, out decimal abono) ? abono : 0m)));

    public async Task CargarAsync()
    {
        var opciones = await ventas.ObtenerOpcionesAsync();
        Canales.Reemplazar(opciones.Canales);
        MetodosPago.Reemplazar(opciones.MetodosPago);
        Clientes.Reemplazar(opciones.Clientes);
        CanalSeleccionado ??= Canales.FirstOrDefault();
        MetodoSeleccionado ??= MetodosPago.FirstOrDefault();

        if (Categorias.Count == 0)
        {
            Categorias.Add(TodasLasCategorias);
            foreach (var categoria in await productos.ListarCategoriasAsync())
            {
                Categorias.Add(categoria);
            }

            CategoriaSeleccionada = TodasLasCategorias;
        }

        await CargarProductosAsync();
    }

    partial void OnTextoChanged(string value) => Filtrar();

    partial void OnCategoriaSeleccionadaChanged(OpcionDeLista? value) => Filtrar();

    // Al elegir una clienta guardada se propone su contacto.
    partial void OnClienteChanged(string value)
    {
        var guardado = Clientes.FirstOrDefault(c =>
            TextoDeBusqueda.Normalizar(c.Nombre) == TextoDeBusqueda.Normalizar(value));
        if (guardado?.Contacto is not null && string.IsNullOrWhiteSpace(Contacto))
        {
            Contacto = guardado.Contacto;
        }
    }

    [RelayCommand]
    private void Agregar()
    {
        if (ProductoSeleccionado is not { } vendible)
        {
            Aviso.MostrarError("Elija un producto de la lista.");
            return;
        }

        if (!int.TryParse(Cantidad.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out int cantidad) || cantidad <= 0)
        {
            Aviso.MostrarError("La cantidad debe ser un número entero mayor que cero.");
            return;
        }

        var producto = vendible.Producto;
        decimal precio = producto.PrecioVenta;
        if (!string.IsNullOrWhiteSpace(Precio) && (!FormatoMoneda.TryInterpretar(Precio, out precio) || precio < 0))
        {
            Aviso.MostrarError("Escriba el precio por unidad, por ejemplo 45.000, o déjelo vacío para usar el de la lista.");
            return;
        }

        var existente = Lineas.FirstOrDefault(l => l.ProductoId == producto.Id);
        int total = cantidad + (existente?.Cantidad ?? 0);
        if (total > producto.StockActual)
        {
            Aviso.MostrarError(existente is null
                ? $"No hay suficiente stock de \"{producto.Nombre}\": hay {producto.StockActual}."
                : $"No hay suficiente stock de \"{producto.Nombre}\": hay {producto.StockActual} y en la venta ya van {existente.Cantidad}.");
            return;
        }

        // Si el producto ya está en la venta se suma la cantidad; un precio escrito reemplaza al anterior.
        var linea = new LineaCarrito(
            producto.Id,
            producto.Nombre,
            total,
            existente is not null && string.IsNullOrWhiteSpace(Precio) ? existente.PrecioUnitario : precio,
            producto.Costo);
        if (existente is null)
        {
            Lineas.Add(linea);
        }
        else
        {
            Lineas[Lineas.IndexOf(existente)] = linea;
        }

        Cantidad = "1";
        Precio = string.Empty;
        if (linea.PrecioUnitario < producto.Costo)
        {
            Aviso.MostrarAdvertencia(
                $"\"{producto.Nombre}\" quedó por debajo de su precio real ({FormatoMoneda.Formatear(producto.Costo)}).");
        }
        else
        {
            Aviso.Ocultar();
        }

        AvisarCambioDeTotales();
    }

    [RelayCommand]
    private void Quitar(LineaCarrito? linea)
    {
        if (linea is not null && Lineas.Remove(linea))
        {
            AvisarCambioDeTotales();
        }
    }

    [RelayCommand]
    private void Vaciar()
    {
        Lineas.Clear();
        Aviso.Ocultar();
        AvisarCambioDeTotales();
    }

    [RelayCommand]
    private async Task ConfirmarAsync()
    {
        if (CanalSeleccionado is null)
        {
            Aviso.MostrarError("Elija el canal de venta.");
            return;
        }

        decimal? comision = null;
        if (AplicarComision)
        {
            if (!decimal.TryParse(Comision, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal porcentaje))
            {
                Aviso.MostrarError("Escriba el porcentaje de la comisión, por ejemplo 10 o 7,5.");
                return;
            }

            comision = porcentaje;
        }

        decimal abono = 0m;
        if (EsCredito && !string.IsNullOrWhiteSpace(Abono) && !FormatoMoneda.TryInterpretar(Abono, out abono))
        {
            Aviso.MostrarError("Escriba el abono como un valor, por ejemplo 0 o 20.000.");
            return;
        }

        var datos = new NuevaVenta(
            Cliente,
            Contacto,
            CanalSeleccionado.Id,
            EsCredito,
            comision,
            MetodoSeleccionado?.Id,
            abono,
            [.. Lineas.Select(l => new LineaVentaNueva(l.ProductoId, l.Cantidad, l.PrecioUnitario))]);
        var resultado = await ventas.RegistrarAsync(datos);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        LimpiarVenta();
        await CargarAsync();
        Aviso.MostrarExito($"Venta N° {resultado.Valor.Numero} registrada.");
        VentaRegistrada?.Invoke(this, EventArgs.Empty);
    }

    private async Task CargarProductosAsync()
    {
        _todos = [.. (await productos.BuscarAsync(new FiltroProductos())).Select(p => new ProductoVendible(
            p,
            p.ImagenId is null ? null : imagenes.RutaMiniatura(p.ImagenId),
            p.ImagenId is null ? null : imagenes.RutaDetalle(p.ImagenId)))];
        Filtrar();
    }

    private void Filtrar()
    {
        string texto = TextoDeBusqueda.Normalizar(Texto);
        Guid? categoria = CategoriaSeleccionada is { } c && c != TodasLasCategorias ? c.Id : null;
        string? nombreCategoria = categoria is null ? null : CategoriaSeleccionada!.Nombre;
        Guid? seleccionado = ProductoSeleccionado?.Producto.Id;

        Productos.Clear();
        foreach (var producto in _todos.Where(p =>
            (nombreCategoria is null || p.Producto.Categoria == nombreCategoria)
            && (texto.Length == 0
                || TextoDeBusqueda.Normalizar(p.Producto.Nombre).Contains(texto, StringComparison.Ordinal)
                || (p.Producto.Codigo?.Contains(Texto.Trim(), StringComparison.OrdinalIgnoreCase) ?? false))))
        {
            Productos.Add(producto);
        }

        ProductoSeleccionado = Productos.FirstOrDefault(p => p.Producto.Id == seleccionado);
    }

    private void LimpiarVenta()
    {
        Lineas.Clear();
        Cliente = string.Empty;
        Contacto = string.Empty;
        EsCredito = false;
        AplicarComision = false;
        Comision = string.Empty;
        Abono = "0";
        Cantidad = "1";
        Precio = string.Empty;
        Texto = string.Empty;
        CanalSeleccionado = Canales.FirstOrDefault();
        MetodoSeleccionado = MetodosPago.FirstOrDefault();
        AvisarCambioDeTotales();
    }

    private decimal CalcularBruto() => Lineas.Sum(l => l.Subtotal);

    private decimal CalcularComision()
    {
        if (!AplicarComision
            || !decimal.TryParse(Comision, NumberStyles.Number, CultureInfo.CurrentCulture, out decimal porcentaje)
            || !Percentage.EstaEnRango(porcentaje))
        {
            return 0m;
        }

        return Percentage.De(porcentaje).AplicarA(Money.De(CalcularBruto())).Valor;
    }

    private void AvisarCambioDeTotales()
    {
        OnPropertyChanged(nameof(SinLineas));
        OnPropertyChanged(nameof(Bruto));
        OnPropertyChanged(nameof(ComisionValor));
        OnPropertyChanged(nameof(Neto));
        OnPropertyChanged(nameof(Saldo));
    }
}
