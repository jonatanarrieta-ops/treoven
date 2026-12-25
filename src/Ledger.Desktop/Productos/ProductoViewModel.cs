using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;
using Ledger.Domain.Productos;

namespace Ledger.Desktop.Productos;

public sealed partial class ProductoViewModel : ObservableObject
{
    private const string ProductoNoExiste = "Ese producto ya no existe. La lista se va a actualizar.";

    private readonly IServicioDeProductos _servicio;
    private readonly IDialogos _dialogos;
    private Guid? _id;
    private Contenido? _sinCambios;
    private bool _guardado;

    public ProductoViewModel(IServicioDeProductos servicio, IAlmacenDeImagenes imagenes, IDialogos dialogos)
    {
        _servicio = servicio;
        _dialogos = dialogos;
        Foto = new FotoEnEdicion(servicio, imagenes, dialogos, Aviso);
    }

    public event EventHandler<bool>? CerrarSolicitado;

    public Aviso Aviso { get; } = new();

    public FotoEnEdicion Foto { get; }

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

    public string? AdvertenciaAlCerrar =>
        _guardado || (Escrito == _sinCambios && !Foto.Cambio) ? null
        : EsNuevo ? "¿Descartar este producto? Lo que escribió no se guardará."
        : $"¿Descartar los cambios de \"{_sinCambios?.Nombre}\"? Lo que escribió no se guardará.";

    private Contenido Escrito =>
        new(Codigo, Nombre, CategoriaSeleccionada?.Id, Costo, PrecioVenta, StockInicial, StockMinimo, Activo);

    public async Task<bool> CargarAsync(Guid? id)
    {
        var categorias = await _servicio.ListarCategoriasAsync();
        Categorias.Clear();
        Categorias.Add(new Opcion(null, "Sin categoría"));
        foreach (var categoria in categorias)
        {
            Categorias.Add(new Opcion(categoria.Id, categoria.Nombre));
        }

        CategoriaSeleccionada = Categorias[0];
        if (id is Guid productoId && !await CargarProductoAsync(productoId))
        {
            return false;
        }

        _sinCambios = Escrito;
        return true;
    }

    public void DescartarSiNoSeGuardo() => Foto.Cerrar(conservar: _guardado);

    [RelayCommand]
    private async Task NuevaCategoriaAsync()
    {
        string? nombre = await _dialogos.PedirTextoAsync(
            "Nueva categoría", "Escriba el nombre de la categoría (por ejemplo: Bebidas, Aseo).", "Crear");
        if (nombre is null)
        {
            return;
        }

        var creada = await _servicio.CrearCategoriaAsync(nombre);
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
    private async Task GuardarAsync()
    {
        if (Foto.Preparando)
        {
            Aviso.MostrarError("Espere a que la foto esté lista y guarde de nuevo.");
            return;
        }

        if (!TryLeerFormulario(out var datos, out int stockInicial, out string? error))
        {
            Aviso.MostrarError(error!);
            return;
        }

        var resultado = _id is Guid id
            ? await _servicio.EditarAsync(id, datos)
            : await _servicio.CrearAsync(datos, stockInicial);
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
            || !await _dialogos.ConfirmarAsync(
                "Eliminar producto", $"¿Eliminar \"{Nombre}\"? Esta acción no se puede deshacer.", "Eliminar"))
        {
            return;
        }

        var resultado = await _servicio.EliminarAsync(id);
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
    private void Cancelar() => CerrarSolicitado?.Invoke(this, false);

    private async Task<bool> CargarProductoAsync(Guid id)
    {
        var producto = await _servicio.ObtenerAsync(id);
        if (producto is null)
        {
            await _dialogos.AvisarAsync("Producto", ProductoNoExiste);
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
        Foto.Mostrar(producto.ImagenId);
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

        if (!TryLeerStock(StockMinimo, "stock mínimo", out int? minimo, out error))
        {
            return false;
        }

        if (EsNuevo)
        {
            if (!TryLeerStock(StockInicial, "stock inicial", out int? inicial, out error))
            {
                return false;
            }

            stockInicial = inicial ?? 0;
        }

        datos = new ProductoEditado(
            Codigo, Nombre, CategoriaSeleccionada?.Id, costo, precio, minimo, Activo, Foto.Nueva, Foto.SeQuito);
        return true;
    }

    private static bool TryLeerStock(string texto, string campo, out int? unidades, out string? error)
    {
        unidades = TextoDeLinea.LeerEntero(texto);
        error = unidades > TextoDeLinea.CantidadMaxima
                ? TextoDeLinea.Senalar(FechasEnTexto.ConMayuscula(campo), TextoDeLinea.CantidadDeMas)
            : unidades is null && !string.IsNullOrWhiteSpace(texto) ? $"El {campo} debe ser un número entero."
            : null;
        return error is null;
    }

    private bool TryPrecios(out decimal costo, out decimal precio)
    {
        precio = 0m;
        return FormatoMoneda.TryInterpretar(Costo, out costo) && FormatoMoneda.TryInterpretar(PrecioVenta, out precio);
    }

    private sealed record Contenido(
        string Codigo, string Nombre, Guid? CategoriaId, string Costo, string PrecioVenta, string StockInicial, string StockMinimo,
        bool Activo);
}
