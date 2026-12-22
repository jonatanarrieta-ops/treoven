using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Application.Productos;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ventas.Lista;

// La lista de ventas agrupada por día. Lo que se hace con la venta elegida está en DetalleVentaViewModel.
public sealed partial class VentasViewModel : ObservableObject
{
    private readonly IServicioDeConsultaDeVentas _consulta;
    private readonly VentaPorAbrir _ventaPorAbrir;
    private readonly IAlmacenDeImagenes _imagenes;
    private readonly TimeProvider _reloj;
    private readonly EsperaAlEscribir _espera = new();
    private readonly TurnoDeConsulta _turnos = new();
    private bool _cargado;
    private readonly RecargaDeLista _recarga = new();
    private Guid? _ventaPorElegir;

    public VentasViewModel(
        IServicioDeConsultaDeVentas consulta,
        DetalleVentaViewModel detalle,
        VentaPorAbrir ventaPorAbrir,
        IAlmacenDeImagenes imagenes,
        TimeProvider reloj)
    {
        _consulta = consulta;
        _ventaPorAbrir = ventaPorAbrir;
        _imagenes = imagenes;
        _reloj = reloj;
        Estados =
        [
            new(null, "Todas", ElegirEstado),
            new(EstadoVenta.ConSaldo, "Deben", ElegirEstado),
            new(EstadoVenta.Pagada, "Pagadas", ElegirEstado),
            new(EstadoVenta.Anulada, "Anuladas", ElegirEstado),
        ];
        Detalle = detalle;
        Detalle.Cambio += async (_, _) => await BuscarAsync();
    }

    public DetalleVentaViewModel Detalle { get; }

    public ObservableCollection<FilaDeVenta> Ventas { get; } = [];

    public IReadOnlyList<OpcionDeFiltro<EstadoVenta?>> Estados { get; }

    public IReadOnlyList<OpcionDePeriodo> OpcionesDePeriodo { get; } = Periodos.Opciones;

    [ObservableProperty]
    public partial string Texto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial OpcionDeFiltro<EstadoVenta?>? EstadoSeleccionado { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EligeFechas))]
    public partial OpcionDePeriodo? PeriodoSeleccionado { get; set; }

    [ObservableProperty]
    public partial DateTime? Desde { get; set; }

    [ObservableProperty]
    public partial DateTime? Hasta { get; set; }

    [ObservableProperty]
    public partial FilaDeVenta? VentaSeleccionada { get; set; }

    [ObservableProperty]
    public partial string Resumen { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool SinResultados { get; set; }

    [ObservableProperty]
    public partial string MensajeVacio { get; private set; } = string.Empty;

    public bool EligeFechas => PeriodoSeleccionado?.Periodo == Periodo.Rango;

    private DateOnly Hoy => DateOnly.FromDateTime(_reloj.GetLocalNow().Date);

    public async Task CargarAsync()
    {
        if (!_cargado)
        {
            EstadoSeleccionado = Estados[0];
            PeriodoSeleccionado = Periodos.Opciones.First(p => p.Periodo == Periodo.EsteMes);
            var hoy = _reloj.GetLocalNow().Date;
            Desde = new DateTime(hoy.Year, hoy.Month, 1);
            Hasta = hoy;
        }

        // Si se llegó desde otra pantalla con una venta elegida, se muestra esa venta sin importar su fecha.
        if (_ventaPorAbrir.Tomar() is { } elegida)
        {
            _cargado = false;
            EstadoSeleccionado = Estados[0];
            PeriodoSeleccionado = Periodos.Opciones.First(p => p.Periodo == Periodo.Todo);
            Texto = $"#{elegida.Numero}";

            // Se elige en la primera búsqueda que sí se muestre, aunque otra más nueva le gane a esta.
            _ventaPorElegir = elegida.Id;
            await BuscarAsync();
            return;
        }

        await BuscarAsync();
    }

    async partial void OnTextoChanged(string value)
    {
        if (await _espera.EsperarAsync())
        {
            Detalle.Aviso.Ocultar();
            await BuscarAsync();
        }
    }

    async partial void OnEstadoSeleccionadoChanged(OpcionDeFiltro<EstadoVenta?>? value)
    {
        foreach (var opcion in Estados)
        {
            opcion.EsElegida = opcion == value;
        }

        await BuscarSiYaCargoAsync();
    }

    // Nulo solo lo escribe la lista desplegable al soltarse de la pantalla: no es un periodo que alguien haya pedido.
    async partial void OnPeriodoSeleccionadoChanged(OpcionDePeriodo? value)
    {
        if (value is not null)
        {
            await BuscarSiYaCargoAsync();
        }
    }

    async partial void OnDesdeChanged(DateTime? value) => await BuscarSiYaCargoAsync(soloRango: true);

    async partial void OnHastaChanged(DateTime? value) => await BuscarSiYaCargoAsync(soloRango: true);

    async partial void OnVentaSeleccionadaChanged(FilaDeVenta? value)
    {
        // Al refrescar, la tabla suelta la venta elegida y luego se vuelve a elegir: el detalle (y su aviso) no se toca.
        if (!_recarga.EnCurso)
        {
            await MostrarDetalleAsync();
        }
    }

    private void ElegirEstado(OpcionDeFiltro<EstadoVenta?> opcion) => EstadoSeleccionado = opcion;

    private async Task BuscarSiYaCargoAsync(bool soloRango = false)
    {
        if (_cargado && (!soloRango || EligeFechas))
        {
            // Quien cambia los filtros ya pasó a otra cosa: el aviso de lo último que hizo hablaría de una venta que no está.
            Detalle.Aviso.Ocultar();
            await BuscarAsync();
        }
    }

    private async Task BuscarAsync()
    {
        int turno = _turnos.Pedir();
        var resultado = await _consulta.BuscarAsync(FiltroActual());
        bool hayVentas = resultado.Ventas.Count > 0 || await _consulta.HayVentasAsync();
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        MostrarVentas(resultado.Ventas);
        MensajeVacio = hayVentas ? "No hay ventas con estos filtros." : "Todavía no hay ventas. Registre la primera en Vender.";
        MostrarResumen(resultado);
        _cargado = true;

        // Se carga la venta pedida desde otra pantalla, o se cierra el detalle si la elegida ya no entra en los filtros.
        await MostrarDetalleAsync();
    }

    private FiltroVentas FiltroActual()
    {
        var (desde, hasta) = Periodos.Resolver(
            PeriodoSeleccionado?.Periodo ?? Periodo.EsteMes,
            Hoy,
            Desde is DateTime d ? DateOnly.FromDateTime(d) : null,
            Hasta is DateTime h ? DateOnly.FromDateTime(h) : null);
        return new FiltroVentas(Texto, EstadoSeleccionado?.Valor, desde, hasta);
    }

    private void MostrarVentas(IReadOnlyList<VentaResumen> ventas)
    {
        Guid? elegida = _ventaPorElegir ?? VentaSeleccionada?.Venta.Id;
        _ventaPorElegir = null;
        _recarga.Hacer(() =>
        {
            Ventas.Reemplazar(CrearFilas(ventas));
            VentaSeleccionada = Ventas.FirstOrDefault(f => f.Venta.Id == elegida);
        });
    }

    // Se compara con la última que se pidió y no con la que se ve: esa puede estar por cambiar.
    private Task MostrarDetalleAsync() =>
        VentaSeleccionada?.Venta.Id == Detalle.VentaPedida
            ? Task.CompletedTask
            : Detalle.CargarAsync(VentaSeleccionada?.Venta.Id);

    private List<FilaDeVenta> CrearFilas(IReadOnlyList<VentaResumen> ventas)
    {
        var dias = ventas.GroupBy(v => DateOnly.FromDateTime(v.Fecha)).ToDictionary(g => g.Key, g => CrearDia(g.Key, [.. g]));
        return
        [
            .. ventas.Select(v => new FilaDeVenta(
                v,
                dias[DateOnly.FromDateTime(v.Fecha)],
                v.Cliente ?? FilaDeVenta.SinCliente,
                $"{v.Productos} · {FechasEnTexto.Hora(v.Fecha)}",
                [.. v.Muestra.Select(CrearFoto)])),
        ];
    }

    private DiaDeVentas CrearDia(DateOnly fecha, List<VentaResumen> ventas)
    {
        var vigentes = ventas.Where(v => !v.Anulada).ToList();
        return new DiaDeVentas(
            fecha,
            FechasEnTexto.Dia(fecha, Hoy),
            vigentes.Count == 0 ? null : FormatoMoneda.Formatear(vigentes.Sum(v => v.Bruto)));
    }

    private FotoDeVenta CrearFoto(ProductoDeVenta producto) =>
        new(producto.Nombre, producto.ImagenId is null ? null : _imagenes.RutaMiniatura(producto.ImagenId));

    private void MostrarResumen(ResultadoDeVentas resultado)
    {
        int anuladas = resultado.Ventas.Count(v => v.Anulada);
        int vigentes = resultado.Ventas.Count - anuladas;
        string vendido = (vigentes, anuladas) switch
        {
            (0, 0) => "Ninguna venta",
            (0, 1) => "1 venta anulada",
            (0, _) => $"{anuladas} ventas anuladas",
            (1, _) => $"1 venta por {FormatoMoneda.Formatear(resultado.TotalVendido)}",
            _ => $"{vigentes} ventas por {FormatoMoneda.Formatear(resultado.TotalVendido)}",
        };
        Resumen = $"{vendido}. Por cobrar: {FormatoMoneda.Formatear(resultado.PorCobrar)}";
        SinResultados = Ventas.Count == 0;
    }
}
