using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Inventario;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;
using Ledger.Desktop.Productos;
using Ledger.Desktop.Shell;

namespace Ledger.Desktop.Inventario;

// Lo que entró y salió de un producto, del más reciente al más antiguo.
public sealed partial class KardexViewModel : ObservableObject
{
    private const string ProductoNoExiste = "Ese producto ya no existe. La lista se va a actualizar.";

    private readonly IServicioDeInventario _servicio;
    private readonly IAlmacenDeImagenes _imagenes;
    private readonly IDialogos _dialogos;
    private readonly INavegador _navegador;
    private readonly ProductoPorAbrir _porAbrir;
    private readonly TimeProvider _reloj;
    private readonly TurnoDeConsulta _turnos = new();
    private Guid _productoId;
    private bool _abierta;

    public KardexViewModel(
        IServicioDeInventario servicio,
        IAlmacenDeImagenes imagenes,
        IDialogos dialogos,
        INavegador navegador,
        ProductoPorAbrir porAbrir,
        AjusteDeStockViewModel ajuste,
        TimeProvider reloj)
    {
        _servicio = servicio;
        _imagenes = imagenes;
        _dialogos = dialogos;
        _navegador = navegador;
        _porAbrir = porAbrir;
        _reloj = reloj;
        Ajuste = ajuste;
        Ajuste.Registrado += async (_, _) => await ConsultarAsync();
        Fechas = new PeriodoElegido(reloj, Periodos.Opciones, Periodo.UltimosTresMeses);
        Fechas.Cambio += async (_, _) => await ConsultarAsync();
    }

    public AjusteDeStockViewModel Ajuste { get; }

    public PeriodoElegido Fechas { get; }

    public ObservableCollection<FilaDeKardex> Movimientos { get; } = [];

    // Se llegó con "Ajustar stock": la página pone el cursor en las unidades.
    public bool VieneAAjustar { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Titulo), nameof(Detalle), nameof(RutaImagen))]
    public partial ProductoDetalle? Producto { get; private set; }

    // Falso mientras se leen: un producto que sí los tiene no debe decir que no.
    [ObservableProperty]
    public partial bool SinMovimientos { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VerGrafico))]
    public partial TramoDeExistencias? Existencias { get; private set; }

    // Con un solo punto no hay cambio que dibujar.
    public bool VerGrafico => Existencias?.Puntos.Count > 1;

    public DateTime Ahora => _reloj.GetLocalNow().DateTime;

    public string Titulo => Producto is null ? "Movimientos" : $"Movimientos de {Producto.Nombre}";

    public string? RutaImagen => Producto?.ImagenId is { } imagen ? _imagenes.RutaDetalle(imagen) : null;

    // "Código JE-001, Jeans".
    public string Detalle
    {
        get
        {
            if (Producto is null)
            {
                return string.Empty;
            }

            string?[] partes =
            [
                Producto.Codigo is null ? null : $"Código {Producto.Codigo}",
                Producto.Categoria ?? ProductosViewModel.SinCategoria,
                Producto.Activo ? null : "inactivo",
            ];
            return string.Join(", ", partes.Where(p => p is not null));
        }
    }

    // La página puede cargarse más de una vez; el producto pedido se toma en la primera.
    public async Task CargarAsync()
    {
        _abierta = true;
        var pedido = _porAbrir.Tomar();
        VieneAAjustar = pedido?.Ajustar ?? false;
        _productoId = pedido?.ProductoId ?? _productoId;
        Ajuste.ProductoId = _productoId;
        await ConsultarAsync();
    }

    // Quien ya salió está en otra pantalla: lo que se siga leyendo no debe avisarle ni sacarlo de ella.
    public void AlSalir() => _abierta = false;

    [RelayCommand]
    private void Volver() => _navegador.IrA(typeof(ProductosPage));

    private async Task ConsultarAsync()
    {
        int turno = _turnos.Pedir();
        var (desde, hasta) = Fechas.Rango;
        var kardex = await _servicio.ConsultarKardexAsync(_productoId, desde, hasta);
        if (!_abierta || !_turnos.EsVigente(turno))
        {
            return;
        }

        if (kardex is null)
        {
            await _dialogos.AvisarAsync("Movimientos de inventario", ProductoNoExiste);
            Volver();
            return;
        }

        Mostrar(kardex, desde, hasta);
    }

    private void Mostrar(KardexDeProducto kardex, DateOnly? desde, DateOnly? hasta)
    {
        var hoy = DateOnly.FromDateTime(Ahora);
        bool llegaHastaHoy = hasta is null || hasta >= hoy;
        Producto = kardex.Producto;
        Existencias = TramoDeExistencias.De(kardex, desde, hasta, Ahora);
        Movimientos.Reemplazar(kardex.Movimientos.Select((m, i) =>
            new FilaDeKardex(m, DiaDeKardex.De(m.Fecha, hoy), EsElUltimo: i == 0 && llegaHastaHoy)));
        SinMovimientos = Movimientos.Count == 0;
    }
}
