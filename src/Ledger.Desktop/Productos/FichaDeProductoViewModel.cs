using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Inventario;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Desktop.Inventario;
using Ledger.Desktop.Shell;

namespace Ledger.Desktop.Productos;

// El producto elegido en la bodega, con sus últimos movimientos y lo que se puede hacer con él.
public sealed partial class FichaDeProductoViewModel(
    IServicioDeInventario inventario,
    IAlmacenDeImagenes imagenes,
    IEditorDeProductos editor,
    INavegador navegador,
    ProductoPorAbrir porAbrir,
    TimeProvider reloj) : ObservableObject
{
    private const int MovimientosALaVista = 3;

    private readonly TurnoDeConsulta _turnos = new();

    // Se editó: hay que volver a leer la bodega.
    public event EventHandler? Cambio;

    public ObservableCollection<MovimientoDeFicha> Movimientos { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayProducto), nameof(RutaImagen), nameof(Detalle), nameof(Ganancia))]
    public partial ProductoEnBodega? Producto { get; private set; }

    // Falso mientras se leen: un producto que sí los tiene no debe decir que no.
    [ObservableProperty]
    public partial bool SinMovimientos { get; private set; }

    public Guid? Id => Producto?.Producto.Id;

    public bool HayProducto => Producto is not null;

    public string? RutaImagen => Producto?.Producto.ImagenId is { } imagen ? imagenes.RutaDetalle(imagen) : null;

    public string Ganancia => Producto?.Ganancia is int ganancia ? FormatoPorcentaje.Formatear(ganancia) : "—";

    // "Código 7702001 · Jeans · mínimo 5".
    public string Detalle
    {
        get
        {
            if (Producto?.Producto is not { } producto)
            {
                return string.Empty;
            }

            string?[] partes =
            [
                producto.Activo ? null : "Inactivo",
                producto.Codigo is null ? null : $"Código {producto.Codigo}",
                producto.Categoria ?? ProductosViewModel.SinCategoria,
                producto.StockMinimo is int minimo ? $"mínimo {minimo}" : null,
            ];
            return string.Join(" · ", partes.Where(p => p is not null));
        }
    }

    public async Task MostrarAsync(ProductoEnBodega? producto)
    {
        int turno = _turnos.Pedir();
        bool esOtro = producto?.Producto.Id != Id;
        Producto = producto;
        if (esOtro)
        {
            Movimientos.Clear();
            SinMovimientos = false;
        }

        if (producto is null)
        {
            return;
        }

        var ultimos = await inventario.UltimosMovimientosAsync(producto.Producto.Id, MovimientosALaVista);
        if (_turnos.EsVigente(turno))
        {
            var hoy = DateOnly.FromDateTime(reloj.GetLocalNow().DateTime);
            Movimientos.Reemplazar(ultimos.Select(m => MovimientoDeFicha.De(m, hoy)));
            SinMovimientos = Movimientos.Count == 0;
        }
    }

    [RelayCommand]
    private async Task EditarAsync()
    {
        if (Id is Guid id && await editor.EditarAsync(id))
        {
            Cambio?.Invoke(this, EventArgs.Empty);
        }
    }

    [RelayCommand]
    private void VerMovimientos() => AbrirMovimientos(ajustar: false);

    [RelayCommand]
    private void AjustarStock() => AbrirMovimientos(ajustar: true);

    private void AbrirMovimientos(bool ajustar)
    {
        if (Id is Guid id)
        {
            porAbrir.Pedir(id, ajustar);
            navegador.IrA(typeof(KardexPage));
        }
    }
}
