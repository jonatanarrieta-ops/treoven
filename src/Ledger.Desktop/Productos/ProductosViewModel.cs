using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Desktop.Inventario;
using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Desktop.Productos;

public sealed record ProductoFila(ProductoResumen Producto, string? RutaMiniatura, string? RutaImagen)
{
    public string NombreVisible => Producto.Activo ? Producto.Nombre : $"{Producto.Nombre} (inactivo)";
}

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

public sealed partial class ProductosViewModel(
    IServicioDeProductos servicio,
    IAlmacenDeImagenes imagenes,
    IEditorDeProductos editor,
    IVisorDeInventario inventario) : ObservableObject
{
    private readonly EsperaAlEscribir _espera = new();
    private readonly TurnoDeConsulta _turnos = new();
    private bool _cargado;

    public ObservableCollection<ProductoFila> Productos { get; } = [];

    public ObservableCollection<Opcion> Categorias { get; } = [];

    [ObservableProperty]
    public partial string Texto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Opcion? CategoriaSeleccionada { get; set; }

    [ObservableProperty]
    public partial bool MostrarInactivos { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SinResultados), nameof(Resumen))]
    public partial int Cantidad { get; set; }

    public bool SinResultados => _cargado && Cantidad == 0;

    public string Resumen => Cantidad == 1 ? "1 producto" : $"{Cantidad} productos";

    public async Task CargarAsync()
    {
        if (Categorias.Count == 0)
        {
            Categorias.Add(new Opcion(null, "Todas las categorías"));
            foreach (var categoria in await servicio.ListarCategoriasAsync())
            {
                Categorias.Add(new Opcion(categoria.Id, categoria.Nombre));
            }

            CategoriaSeleccionada = Categorias[0];
        }

        await BuscarAsync();
    }

    async partial void OnTextoChanged(string value)
    {
        if (await _espera.EsperarAsync())
        {
            await BuscarAsync();
        }
    }

    async partial void OnCategoriaSeleccionadaChanged(Opcion? value)
    {
        if (_cargado)
        {
            await BuscarAsync();
        }
    }

    async partial void OnMostrarInactivosChanged(bool value) => await BuscarAsync();

    [RelayCommand]
    private async Task NuevoAsync()
    {
        if (await editor.EditarAsync(null))
        {
            await BuscarAsync();
        }
    }

    [RelayCommand]
    private async Task EditarAsync(ProductoFila? fila)
    {
        if (fila is not null && await editor.EditarAsync(fila.Producto.Id))
        {
            await BuscarAsync();
        }
    }

    [RelayCommand]
    private async Task VerInventarioAsync(ProductoFila? fila)
    {
        if (fila is not null && await inventario.AbrirAsync(fila.Producto.Id))
        {
            await BuscarAsync();
        }
    }

    private async Task BuscarAsync()
    {
        var filtro = new FiltroProductos(Texto, CategoriaSeleccionada?.Id, MostrarInactivos);
        int turno = _turnos.Pedir();
        var productos = await servicio.BuscarAsync(filtro);
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        Productos.Clear();
        foreach (var producto in productos)
        {
            Productos.Add(new ProductoFila(
                producto,
                producto.ImagenId is null ? null : imagenes.RutaMiniatura(producto.ImagenId),
                producto.ImagenId is null ? null : imagenes.RutaDetalle(producto.ImagenId)));
        }

        _cargado = true;
        Cantidad = Productos.Count;
        OnPropertyChanged(nameof(SinResultados));
    }
}
