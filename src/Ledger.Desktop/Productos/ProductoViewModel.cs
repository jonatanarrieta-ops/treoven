using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Desktop.Inventario;
using Ledger.Domain.Common;
using Ledger.Domain.Productos;

namespace Ledger.Desktop.Productos;

public sealed partial class ProductoViewModel(
    IServicioDeProductos servicio,
    IAlmacenDeImagenes imagenes,
    IDialogos dialogos,
    IVisorDeInventario inventario) : ObservableObject
{
    private const string ProductoNoExiste = "Ese producto ya no existe. La lista se va a actualizar.";

    private Guid? _id;
    private string? _imagenNueva;
    private bool _quitarImagen;
    private bool _guardado;

    public event EventHandler<bool>? CerrarSolicitado;

    // Los ajustes de stock se guardan al momento, aunque luego se cancele el formulario.
    public bool HuboAjustesDeStock { get; private set; }

    public Aviso Aviso { get; } = new();

    public ObservableCollection<Opcion> Categorias { get; } = [];

    [ObservableProperty]
    public partial string Titulo { get; set; } = "Nuevo producto";

    [ObservableProperty]
    public partial bool EsNuevo { get; set; } = true;

    [ObservableProperty]
    public partial bool PuedeEliminarse { get; set; }

    [ObservableProperty]
    public partial string Codigo { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Nombre { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Opcion? CategoriaSeleccionada { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Margen), nameof(PrecioPorDebajoDelCosto))]
    public partial string Costo { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Margen), nameof(PrecioPorDebajoDelCosto))]
    public partial string PrecioVenta { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StockInicial { get; set; } = "0";

    [ObservableProperty]
    public partial int StockActual { get; set; }

    [ObservableProperty]
    public partial string StockMinimo { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool Activo { get; set; } = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneImagen))]
    public partial string? RutaVistaPrevia { get; set; }

    public bool TieneImagen => RutaVistaPrevia is not null;

    public bool PrecioPorDebajoDelCosto =>
        TryPrecios(out decimal costo, out decimal precio)
        && Producto.EsPrecioMenorQueCosto(Money.De(costo), Money.De(precio));

    public string Margen
    {
        get
        {
            if (!TryPrecios(out decimal costo, out decimal precio))
            {
                return string.Empty;
            }

            string porcentaje = Rentabilidad.Porcentaje(Money.De(costo), Money.De(precio)) is int valor
                ? $" ({FormatoPorcentaje.Formatear(valor)})"
                : string.Empty;
            return $"Ganancia por unidad: {FormatoMoneda.Formatear(precio - costo)}{porcentaje}";
        }
    }

    // Devuelve false si el producto ya no existe (por ejemplo, se eliminó mientras la lista seguía abierta).
    public async Task<bool> CargarAsync(Guid? id)
    {
        var categorias = await servicio.ListarCategoriasAsync();
        Categorias.Clear();
        Categorias.Add(new Opcion(null, "Sin categoría"));
        foreach (var categoria in categorias)
        {
            Categorias.Add(new Opcion(categoria.Id, categoria.Nombre));
        }

        CategoriaSeleccionada = Categorias[0];
        return id is not Guid productoId || await CargarProductoAsync(productoId);
    }

    public void DescartarSiNoSeGuardo()
    {
        if (!_guardado && _imagenNueva is not null)
        {
            servicio.DescartarImagen(_imagenNueva);
            _imagenNueva = null;
        }
    }

    [RelayCommand]
    private async Task NuevaCategoriaAsync()
    {
        string? nombre = await dialogos.PedirTextoAsync(
            "Nueva categoría", "Escriba el nombre de la categoría (por ejemplo: Bebidas, Aseo).", "Crear");
        if (nombre is null)
        {
            return;
        }

        var creada = await servicio.CrearCategoriaAsync(nombre);
        if (!creada.EsExitoso)
        {
            Aviso.MostrarError(creada.Error!);
            return;
        }

        var opcion = Categorias.FirstOrDefault(c => c.Id == creada.Valor.Id);
        if (opcion is null)
        {
            opcion = new Opcion(creada.Valor.Id, creada.Valor.Nombre);
            Categorias.Add(opcion);
        }

        CategoriaSeleccionada = opcion;
        Aviso.Ocultar();
    }

    [RelayCommand]
    private async Task ElegirImagenAsync()
    {
        string? ruta = dialogos.ElegirImagen();
        if (ruta is null)
        {
            return;
        }

        var preparada = await servicio.PrepararImagenAsync(ruta);
        if (!preparada.EsExitoso)
        {
            Aviso.MostrarError(preparada.Error!);
            return;
        }

        if (_imagenNueva is not null)
        {
            servicio.DescartarImagen(_imagenNueva);
        }

        _imagenNueva = preparada.Valor;
        _quitarImagen = false;
        RutaVistaPrevia = imagenes.RutaDetalle(_imagenNueva);
        Aviso.Ocultar();
    }

    [RelayCommand]
    private void QuitarImagen()
    {
        if (_imagenNueva is not null)
        {
            servicio.DescartarImagen(_imagenNueva);
            _imagenNueva = null;
        }

        _quitarImagen = true;
        RutaVistaPrevia = null;
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (!TryLeerFormulario(out var datos, out int stockInicial, out string? error))
        {
            Aviso.MostrarError(error!);
            return;
        }

        var resultado = _id is Guid id
            ? await servicio.EditarAsync(id, datos)
            : await servicio.CrearAsync(datos, stockInicial);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        _guardado = true;
        CerrarSolicitado?.Invoke(this, true);
    }

    [RelayCommand]
    private async Task EliminarAsync()
    {
        if (_id is not Guid id
            || !await dialogos.ConfirmarAsync(
                "Eliminar producto", $"¿Eliminar \"{Nombre}\"? Esta acción no se puede deshacer.", "Eliminar"))
        {
            return;
        }

        var resultado = await servicio.EliminarAsync(id);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        DescartarSiNoSeGuardo();
        _guardado = true;
        CerrarSolicitado?.Invoke(this, true);
    }

    [RelayCommand]
    private async Task VerInventarioAsync()
    {
        if (_id is Guid id && await inventario.AbrirAsync(id))
        {
            HuboAjustesDeStock = true;
            var producto = await servicio.ObtenerAsync(id);
            StockActual = producto?.StockActual ?? StockActual;
            PuedeEliminarse = producto?.PuedeEliminarse ?? PuedeEliminarse;
        }
    }

    [RelayCommand]
    private void Cancelar() => CerrarSolicitado?.Invoke(this, false);

    private async Task<bool> CargarProductoAsync(Guid id)
    {
        var producto = await servicio.ObtenerAsync(id);
        if (producto is null)
        {
            await dialogos.AvisarAsync("Producto", ProductoNoExiste);
            return false;
        }

        _id = id;
        EsNuevo = false;
        Titulo = "Editar producto";
        Codigo = producto.Codigo ?? string.Empty;
        Nombre = producto.Nombre;
        CategoriaSeleccionada = Categorias.FirstOrDefault(c => c.Id == producto.CategoriaId)
                                ?? AgregarCategoriaInactiva(producto.CategoriaId);
        Costo = FormatoMoneda.ParaEditar(producto.Costo);
        PrecioVenta = FormatoMoneda.ParaEditar(producto.PrecioVenta);
        StockActual = producto.StockActual;
        StockMinimo = producto.StockMinimo?.ToString(System.Globalization.CultureInfo.CurrentCulture) ?? string.Empty;
        Activo = producto.Activo;
        PuedeEliminarse = producto.PuedeEliminarse;
        RutaVistaPrevia = producto.ImagenId is null ? null : imagenes.RutaDetalle(producto.ImagenId);
        return true;
    }

    // Una categoría desactivada después de asignarla debe seguir viéndose en el producto que la tiene.
    private Opcion AgregarCategoriaInactiva(Guid? categoriaId)
    {
        if (categoriaId is null)
        {
            return Categorias[0];
        }

        var opcion = new Opcion(categoriaId, "(categoría desactivada)");
        Categorias.Add(opcion);
        return opcion;
    }

    private bool TryLeerFormulario(out ProductoEditado datos, out int stockInicial, out string? error)
    {
        datos = null!;
        stockInicial = 0;
        error = null;

        if (!FormatoMoneda.TryInterpretar(Costo, out decimal costo))
        {
            error = "Escriba el precio real (lo que le cuesta el producto), por ejemplo 14.900.";
            return false;
        }

        if (!FormatoMoneda.TryInterpretar(PrecioVenta, out decimal precio))
        {
            error = "Escriba el precio de venta, por ejemplo 35.000.";
            return false;
        }

        int? minimo = null;
        if (!string.IsNullOrWhiteSpace(StockMinimo))
        {
            if (!int.TryParse(StockMinimo.Trim(), out int valor))
            {
                error = "El stock mínimo debe ser un número entero.";
                return false;
            }

            minimo = valor;
        }

        if (EsNuevo && !string.IsNullOrWhiteSpace(StockInicial) && !int.TryParse(StockInicial.Trim(), out stockInicial))
        {
            error = "El stock inicial debe ser un número entero.";
            return false;
        }

        datos = new ProductoEditado(
            Codigo, Nombre, CategoriaSeleccionada?.Id, costo, precio, minimo, Activo, _imagenNueva, _quitarImagen);
        return true;
    }

    private bool TryPrecios(out decimal costo, out decimal precio)
    {
        precio = 0m;
        return FormatoMoneda.TryInterpretar(Costo, out costo) && FormatoMoneda.TryInterpretar(PrecioVenta, out precio);
    }
}
