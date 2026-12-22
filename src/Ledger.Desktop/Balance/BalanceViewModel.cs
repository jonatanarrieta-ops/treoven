using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Balance;
using Ledger.Desktop.Common;
using Ledger.Desktop.Productos;
using Ledger.Domain.Balance;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Balance;

// Un renglón de "Lo que tiene hoy".
public sealed record DatoDeLaTienda(string Nombre, string Valor, string? Nota = null);

// El balance de un periodo. Las copias guardadas están en BalancesGuardadosViewModel.
public sealed partial class BalanceViewModel : ObservableObject
{
    private readonly IServicioDeBalance _servicio;
    private readonly TimeProvider _reloj;
    private readonly TurnoDeConsulta _turnos = new();
    private BalanceDelPeriodo? _balance;

    public BalanceViewModel(IServicioDeBalance servicio, BalancesGuardadosViewModel guardados, TimeProvider reloj)
    {
        _servicio = servicio;
        _reloj = reloj;
        Guardados = guardados;

        // "Todas las fechas" no aplica: un balance siempre es de un periodo con su periodo anterior. "Últimos 3 meses" es
        // para buscar compras y movimientos.
        Fechas = new PeriodoElegido(
            reloj, [.. Periodos.Opciones.Where(p => p.Periodo is not (Periodo.Todo or Periodo.UltimosTresMeses))], Periodo.EsteMes);
        Fechas.Cambio += async (_, _) => await CalcularAsync();
        guardados.Elegido += async (_, balance) => await VerAsync(balance);
        guardados.Eliminado += (_, resultado) => AvisarDeEliminado(resultado);
    }

    public Aviso Aviso { get; } = new();

    public PeriodoElegido Fechas { get; }

    public BalancesGuardadosViewModel Guardados { get; }

    [ObservableProperty]
    public partial string TextoPeriodo { get; private set; } = string.Empty;

    // "Le quedaron" o "Pérdida".
    [ObservableProperty]
    public partial string TituloDelResultado { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string UtilidadNeta { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool EsGanancia { get; private set; } = true;

    [ObservableProperty]
    public partial IReadOnlyList<EscalonDeBalance> Cascada { get; private set; } = [];

    // Nulo sin ventas: no hay de qué sacar la parte.
    [ObservableProperty]
    public partial DeCadaCien? DeCadaCien { get; private set; }

    // El periodo y el anterior; vacía si del anterior no hay datos.
    [ObservableProperty]
    public partial IReadOnlyList<BarraComparada> Comparacion { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<BarraHorizontal> Categorias { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<BarraHorizontal> Pagos { get; private set; } = [];

    [ObservableProperty]
    public partial string DineroRecibido { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<BarraHorizontal> Canales { get; private set; } = [];

    // Falso mientras se lee: un periodo que sí tiene no debe decir que no.
    [ObservableProperty]
    public partial bool SinVentas { get; private set; }

    [ObservableProperty]
    public partial bool SinPagos { get; private set; }

    [ObservableProperty]
    public partial string TituloDeVentas { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string CuandoVendio { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<BarraVertical> VentasEnElTiempo { get; private set; } = [];

    [ObservableProperty]
    public partial string TituloDeLoQueTiene { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<DatoDeLaTienda> LoQueTiene { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextoGuardar))]
    public partial bool YaGuardado { get; private set; }

    public string TextoGuardar => YaGuardado ? "Balance guardado" : "Guardar balance";

    private DateOnly Hoy => DateOnly.FromDateTime(_reloj.GetLocalNow().Date);

    public async Task CargarAsync()
    {
        await Guardados.CargarAsync();
        await CalcularAsync();
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        if (_balance is not { } balance)
        {
            return;
        }

        var resultado = await _servicio.GuardarAsync(balance.Desde, balance.Hasta);
        await RefrescarGuardadosAsync();
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarAdvertencia(resultado.Error!);
            return;
        }

        Aviso.MostrarExito($"Balance del {TextosDeBalance.Rango(balance.Desde, balance.Hasta)} guardado.");
    }

    private Task VerAsync(BalanceResumen guardado)
    {
        Fechas.ElegirRango(guardado.Desde, guardado.Hasta);
        return CalcularAsync();
    }

    private void AvisarDeEliminado(Resultado resultado)
    {
        MarcarSiEstaGuardado();
        if (resultado.EsExitoso)
        {
            Aviso.MostrarExito("Balance guardado eliminado.");
        }
        else
        {
            Aviso.MostrarError(resultado.Error!);
        }
    }

    private async Task RefrescarGuardadosAsync()
    {
        await Guardados.CargarAsync();
        MarcarSiEstaGuardado();
    }

    private void MarcarSiEstaGuardado() => YaGuardado = _balance is { } b && Guardados.Contiene(b.Desde, b.Hasta);

    private async Task CalcularAsync()
    {
        int turno = _turnos.Pedir();
        if (Fechas.Rango is not (DateOnly desde, DateOnly hasta))
        {
            Aviso.MostrarError("Elija las fechas del balance.");
            return;
        }

        Aviso.Ocultar();
        var balance = await _servicio.CalcularAsync(desde, hasta);
        if (_turnos.EsVigente(turno))
        {
            _balance = balance;
            Mostrar(balance);
        }
    }

    private void Mostrar(BalanceDelPeriodo balance)
    {
        var (desde, hasta, hoy) = (balance.Desde, balance.Hasta, Hoy);
        var datos = balance.Datos;
        TextoPeriodo = TextosDeBalance.Subtitulo(desde, hasta);
        MostrarResultado(balance, hoy);

        Categorias = Graficas.PorMonto(datos.PorCategoria);
        Canales = Graficas.PorCanal(datos.PorCanal);
        SinVentas = datos.Indicadores.VentasBrutas == Money.Cero;
        Pagos = Graficas.PorMonto(datos.DineroPorMetodo);
        SinPagos = Pagos.Count == 0;
        DineroRecibido = FormatoMoneda.Formatear(datos.Indicadores.DineroRecibido.Valor);

        TituloDeVentas = Graficas.VaPorMes(desde, hasta) ? "Ventas por mes" : "Ventas por día";
        CuandoVendio = TextosDeBalance.EnMinuscula(TextosDeBalance.Nombre(desde, hasta, hoy));
        VentasEnElTiempo = Graficas.VentasEnElTiempo(datos.PorDia, desde, hasta, hoy);

        TituloDeLoQueTiene = TextosDeBalance.LoQueTiene(hasta, hoy);
        LoQueTiene = [.. DatosDeLaTienda(datos.Indicadores, balance, hoy)];
        MarcarSiEstaGuardado();
    }

    private void MostrarResultado(BalanceDelPeriodo balance, DateOnly hoy)
    {
        var indicadores = balance.Datos.Indicadores;
        var ganancia = indicadores.UtilidadNeta;
        EsGanancia = ganancia >= Money.Cero;
        UtilidadNeta = FormatoMoneda.Formatear(ganancia.Valor);
        Cascada = Graficas.Cascada(indicadores);
        TituloDelResultado = Cascada[^1].Nombre;
        DeCadaCien = Graficas.DeCadaCien(indicadores.VentasBrutas, ganancia);

        // Sin datos del periodo anterior, una barra en cero confundiría.
        Comparacion = !balance.AnteriorTieneDatos ? [] : Graficas.Comparar(
            TextosDeBalance.Nombre(balance.Desde, balance.Hasta, hoy),
            ganancia.Valor,
            TextosDeBalance.NombreDelAnterior(balance.Desde, balance.Hasta, hoy),
            balance.UtilidadAnterior);
    }

    private static IEnumerable<DatoDeLaTienda> DatosDeLaTienda(IndicadoresDeBalance indicadores, BalanceDelPeriodo balance, DateOnly hoy)
    {
        bool esDeHoy = balance.Hasta >= hoy;
        yield return new(
            esDeHoy ? "Le deben sus clientes" : "Le debían sus clientes", FormatoMoneda.Formatear(indicadores.PorCobrar.Valor));
        yield return new(
            "Mercancía a precio real",
            FormatoMoneda.Formatear(indicadores.InventarioACosto.Valor),
            GrupoDeBodega.EnUnidades(indicadores.UnidadesEnStock));

        // El precio de venta de una fecha pasada no se conoce: solo se guarda el de ahora.
        if (esDeHoy)
        {
            yield return new("Si la vende toda", FormatoMoneda.Formatear(indicadores.InventarioAPrecioDeVenta.Valor));
        }

        yield return new(
            TextosDeBalance.Compro(balance.Desde, balance.Hasta, hoy),
            FormatoMoneda.Formatear(indicadores.Compras.Valor),
            "No se resta: sigue en la tienda");
    }
}
