using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;
using Ledger.Domain.Productos;
using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Desktop.Productos;

public interface IEditorDeProductos
{
    // Devuelve true si se guardó o eliminó algo y hay que refrescar la lista.
    Task<bool> EditarAsync(Guid? productoId);
}

public sealed class EditorDeProductos(IServiceProvider servicios) : IEditorDeProductos
{
    public Task<bool> EditarAsync(Guid? productoId) =>
        servicios.GetRequiredService<VentanaProducto>().EditarAsync(productoId);
}

public enum OrdenDeBodega
{
    PorCategoria,
    MasVendidos,
}

// La bodega: todos los productos en grupos, con los avisos que los filtran. Vive mientras el programa esté abierto, así
// que al volver de otra pantalla siguen los filtros y el producto elegido; los productos se vuelven a leer.
public sealed partial class ProductosViewModel : ObservableObject
{
    public const string SinCategoria = "Sin categoría";

    private static readonly string TituloDeMasVendidos = $"Más vendidos en {Rotacion.DiasQuieto} días";

    private readonly IServicioDeProductos _servicio;
    private readonly IAlmacenDeImagenes _imagenes;
    private readonly IEditorDeProductos _editor;
    private readonly TimeProvider _reloj;
    private readonly TurnoDeConsulta _turnos = new();
    private readonly RecargaDeLista _recarga = new();
    private IReadOnlyList<ProductoEnBodega> _todos = [];
    private bool _leidos;

    public ProductosViewModel(
        IServicioDeProductos servicio,
        IAlmacenDeImagenes imagenes,
        IEditorDeProductos editor,
        FichaDeProductoViewModel ficha,
        TimeProvider reloj)
    {
        _servicio = servicio;
        _imagenes = imagenes;
        _editor = editor;
        _reloj = reloj;
        Ficha = ficha;
        Ficha.Cambio += async (_, _) => await CargarAsync();
        Avisos =
        [
            new(new(TipoDeAviso.Todos), "Todos", o => Elegir(Avisos!, o)),
            new(new(TipoDeAviso.PorReponer), "Por reponer", o => Elegir(Avisos!, o)),
            new(new(TipoDeAviso.SinVender), $"Sin vender en {Rotacion.DiasQuieto} días", o => Elegir(Avisos!, o)),
            new(new(TipoDeAviso.GananciaBaja), $"Ganan menos del {Rentabilidad.MinimoAceptable} %", o => Elegir(Avisos!, o)),
        ];
        Ordenes =
        [
            new(OrdenDeBodega.PorCategoria, "Por categoría", o => Elegir(Ordenes!, o)),
            new(OrdenDeBodega.MasVendidos, "Más vendidos", o => Elegir(Ordenes!, o)),
        ];
        Avisos[0].EsElegida = true;
        Ordenes[0].EsElegida = true;
    }

    public FichaDeProductoViewModel Ficha { get; }

    public ObservableCollection<FilaDeBodega> Filas { get; } = [];

    // Uno a la vez, junto con el texto. Sus cantidades son de toda la bodega y no cambian al buscar.
    public IReadOnlyList<OpcionDeFiltro<AvisoDeBodega>> Avisos { get; }

    public IReadOnlyList<OpcionDeFiltro<OrdenDeBodega>> Ordenes { get; }

    [ObservableProperty]
    public partial string Texto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool MostrarInactivos { get; set; }

    // Los demás avisos son solo de activos: ahí la opción no haría nada, y se guarda para cuando se vuelva a "Todos".
    public bool PuedeMostrarInactivos => AvisoElegido.Tipo == TipoDeAviso.Todos;

    [ObservableProperty]
    public partial FilaDeBodega? FilaSeleccionada { get; set; }

    [ObservableProperty]
    public partial string Resumen { get; private set; } = string.Empty;

    public bool SinProductos => _leidos && _todos.Count == 0;

    public bool SinResultados => _todos.Count > 0 && Filas.Count == 0;

    [ObservableProperty]
    public partial string MensajeSinResultados { get; private set; } = string.Empty;

    private AvisoDeBodega AvisoElegido => Avisos.First(a => a.EsElegida).Valor;

    public async Task CargarAsync()
    {
        int turno = _turnos.Pedir();
        var productos = await _servicio.ListarBodegaAsync();
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        _todos = productos;
        _leidos = true;
        foreach (var aviso in Avisos)
        {
            aviso.Valor.Contar(productos);
        }

        Resumen = GrupoDeBodega.Resumir(productos);
        Mostrar();
        OnPropertyChanged(nameof(SinProductos));

        // El producto de la ficha puede no estar en la lista: el que se acaba de reponer ya no entra en "Por reponer".
        await Ficha.MostrarAsync(productos.FirstOrDefault(p => p.Producto.Id == Ficha.Id));
    }

    partial void OnTextoChanged(string value) => Mostrar();

    partial void OnMostrarInactivosChanged(bool value) => Mostrar();

    async partial void OnFilaSeleccionadaChanged(FilaDeBodega? value)
    {
        if (!_recarga.EnCurso)
        {
            await Ficha.MostrarAsync(value?.Bodega);
        }
    }

    [RelayCommand]
    private async Task NuevoAsync()
    {
        if (await _editor.EditarAsync(null))
        {
            await CargarAsync();
        }
    }

    private void Elegir<T>(IReadOnlyList<OpcionDeFiltro<T>> opciones, OpcionDeFiltro<T> elegida)
    {
        foreach (var otra in opciones.Where(o => o != elegida))
        {
            otra.EsElegida = false;
        }

        OnPropertyChanged(nameof(PuedeMostrarInactivos));
        Mostrar();
    }

    private void Mostrar()
    {
        if (!_leidos)
        {
            return;
        }

        var visibles = Filtrar();
        bool masVendidos = Ordenes.First(o => o.EsElegida).Valor == OrdenDeBodega.MasVendidos;
        MensajeSinResultados = masVendidos && visibles.Count > 0
            ? $"No hay ventas en los últimos {Rotacion.DiasQuieto} días."
            : "No hay productos con estos filtros.";
        _recarga.Hacer(() =>
        {
            Filas.Reemplazar(masVendidos ? PorVentas(visibles) : PorCategoria(visibles));

            // Se suelta primero: si la fila es igual a la de antes, la lista no se enteraría de que hay que elegirla.
            FilaSeleccionada = null;
            FilaSeleccionada = Filas.FirstOrDefault(f => f.Producto.Id == Ficha.Id);
        });
        OnPropertyChanged(nameof(SinResultados));
    }

    // Los empates quedan por nombre, que es como llegan.
    private IEnumerable<FilaDeBodega> PorVentas(IEnumerable<ProductoEnBodega> visibles) => CrearGrupo(
        TituloDeMasVendidos,
        [.. visibles.Where(p => p.VendidasEnElPeriodo > 0).OrderByDescending(p => p.VendidasEnElPeriodo)],
        verVendidas: true);

    private IEnumerable<FilaDeBodega> PorCategoria(IEnumerable<ProductoEnBodega> visibles) => visibles
        .GroupBy(p => p.Producto.Categoria)
        .OrderBy(g => g.Key is null)
        .ThenBy(g => g.Key, StringComparer.CurrentCulture)
        .SelectMany(g => CrearGrupo(g.Key ?? SinCategoria, [.. g], verVendidas: false));

    private List<ProductoEnBodega> Filtrar()
    {
        var aviso = AvisoElegido;
        bool conInactivos = MostrarInactivos && PuedeMostrarInactivos;
        string texto = TextoDeBusqueda.Normalizar(Texto);
        return
        [
            .. _todos
                .Where(p => aviso.Incluye(p) || (conInactivos && !p.Producto.Activo))
                .Where(p => texto.Length == 0 || Contiene(p.Producto, texto)),
        ];
    }

    private static bool Contiene(ProductoResumen producto, string texto) =>
        new[] { producto.Nombre, producto.Codigo, producto.Categoria }
            .Any(t => TextoDeBusqueda.Normalizar(t).Contains(texto, StringComparison.Ordinal));

    private IEnumerable<FilaDeBodega> CrearGrupo(string titulo, IReadOnlyList<ProductoEnBodega> productos, bool verVendidas)
    {
        var grupo = GrupoDeBodega.De(titulo, productos);
        var hoy = DateOnly.FromDateTime(_reloj.GetLocalNow().DateTime);
        return productos.Select(p => new FilaDeBodega(
            p, grupo, p.Producto.ImagenId is { } imagen ? _imagenes.RutaMiniatura(imagen) : null, hoy, verVendidas));
    }
}
