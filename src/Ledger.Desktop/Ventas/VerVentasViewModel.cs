using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Application.Ventas;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ventas;

public sealed record OpcionDeEstado(EstadoVenta? Estado, string Nombre);

public sealed partial class VerVentasViewModel : ObservableObject
{
    private readonly IServicioDeConsultaDeVentas _consulta;
    private readonly VentaPorAbrir _ventaPorAbrir;
    private readonly TimeProvider _reloj;
    private readonly EsperaAlEscribir _espera = new();
    private readonly TurnoDeConsulta _turnos = new();
    private bool _cargado;
    private readonly RecargaDeLista _recarga = new();
    private Guid? _ventaPorElegir;

    public VerVentasViewModel(
        IServicioDeConsultaDeVentas consulta, DetalleVentaViewModel detalle, VentaPorAbrir ventaPorAbrir, TimeProvider reloj)
    {
        _consulta = consulta;
        _ventaPorAbrir = ventaPorAbrir;
        _reloj = reloj;
        Detalle = detalle;
        Detalle.Cambio += async (_, _) => await BuscarAsync();
    }

    public DetalleVentaViewModel Detalle { get; }

    public ObservableCollection<VentaResumen> Ventas { get; } = [];

    public IReadOnlyList<OpcionDeEstado> Estados { get; } =
    [
        new(null, "Todas"),
        new(EstadoVenta.ConSaldo, "Con saldo"),
        new(EstadoVenta.Pagada, "Pagadas"),
        new(EstadoVenta.Anulada, "Anuladas"),
    ];

    public IReadOnlyList<OpcionDePeriodo> OpcionesDePeriodo { get; } = Periodos.Opciones;

    [ObservableProperty]
    public partial string Texto { get; set; } = string.Empty;

    [ObservableProperty]
    public partial OpcionDeEstado? EstadoSeleccionado { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EligeFechas))]
    public partial OpcionDePeriodo? PeriodoSeleccionado { get; set; }

    [ObservableProperty]
    public partial DateTime? Desde { get; set; }

    [ObservableProperty]
    public partial DateTime? Hasta { get; set; }

    [ObservableProperty]
    public partial VentaResumen? VentaSeleccionada { get; set; }

    [ObservableProperty]
    public partial string TotalVendido { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CantidadDeVentas { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PorCobrar { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ClientesQueDeben { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool SinResultados { get; set; }

    public bool EligeFechas => PeriodoSeleccionado?.Periodo == Periodo.Rango;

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
            await BuscarAsync();
        }
    }

    async partial void OnEstadoSeleccionadoChanged(OpcionDeEstado? value) => await BuscarSiYaCargoAsync();

    async partial void OnPeriodoSeleccionadoChanged(OpcionDePeriodo? value) => await BuscarSiYaCargoAsync();

    async partial void OnDesdeChanged(DateTime? value) => await BuscarSiYaCargoAsync(soloRango: true);

    async partial void OnHastaChanged(DateTime? value) => await BuscarSiYaCargoAsync(soloRango: true);

    async partial void OnVentaSeleccionadaChanged(VentaResumen? value)
    {
        // Al refrescar, la tabla suelta la venta elegida y luego se vuelve a elegir: el detalle (y su aviso) no se toca.
        if (!_recarga.EnCurso && value?.Id != Detalle.Venta?.Id)
        {
            await Detalle.CargarAsync(value?.Id);
        }
    }

    private async Task BuscarSiYaCargoAsync(bool soloRango = false)
    {
        if (_cargado && (!soloRango || EligeFechas))
        {
            await BuscarAsync();
        }
    }

    private async Task BuscarAsync()
    {
        int turno = _turnos.Pedir();
        var resultado = await _consulta.BuscarAsync(FiltroActual());
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        await MostrarVentasAsync(resultado.Ventas);
        MostrarResumen(resultado);
        _cargado = true;
    }

    private FiltroVentas FiltroActual()
    {
        var hoy = DateOnly.FromDateTime(_reloj.GetLocalNow().Date);
        var (desde, hasta) = Periodos.Resolver(
            PeriodoSeleccionado?.Periodo ?? Periodo.EsteMes,
            hoy,
            Desde is DateTime d ? DateOnly.FromDateTime(d) : null,
            Hasta is DateTime h ? DateOnly.FromDateTime(h) : null);
        return new FiltroVentas(Texto, EstadoSeleccionado?.Estado, desde, hasta);
    }

    private async Task MostrarVentasAsync(IReadOnlyList<VentaResumen> ventas)
    {
        Guid? elegida = _ventaPorElegir ?? VentaSeleccionada?.Id;
        _ventaPorElegir = null;
        _recarga.Hacer(() =>
        {
            Ventas.Reemplazar(ventas);
            VentaSeleccionada = Ventas.FirstOrDefault(v => v.Id == elegida);
        });

        // Se carga la venta pedida desde otra pantalla, o se cierra el detalle si la elegida ya no entra en los filtros.
        if (VentaSeleccionada?.Id != Detalle.Venta?.Id)
        {
            await Detalle.CargarAsync(VentaSeleccionada?.Id);
        }
    }

    private void MostrarResumen(ResultadoDeVentas resultado)
    {
        int cantidad = resultado.Ventas.Count(v => !v.Anulada);
        TotalVendido = FormatoMoneda.Formatear(resultado.TotalVendido);
        CantidadDeVentas = cantidad == 1 ? "1 venta" : $"{cantidad} ventas";
        PorCobrar = FormatoMoneda.Formatear(resultado.PorCobrar);
        ClientesQueDeben = resultado.ClientesQueDeben switch
        {
            0 => "Nadie debe",
            1 => "1 cliente debe",
            int n => $"{n} clientes deben",
        };
        SinResultados = Ventas.Count == 0;
    }
}
