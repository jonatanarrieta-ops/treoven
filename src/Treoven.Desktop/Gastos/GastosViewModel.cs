using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Treoven.Application.Gastos;
using Treoven.Desktop.Common;
using Treoven.Domain.Gastos;

namespace Treoven.Desktop.Gastos;

public sealed partial class GastosViewModel : ObservableObject, IAvisaAlSalir
{
    private readonly IServicioDeGastos _servicio;
    private readonly GastoPorRegistrar _porRegistrar;
    private readonly TimeProvider _reloj;
    private readonly EsperaAlEscribir _espera;
    private readonly TurnoDeConsulta _turnos = new();
    private bool _cargado;

    public GastosViewModel(
        IServicioDeGastos servicio, FormularioDeGastoViewModel formulario, GastoPorRegistrar porRegistrar, TimeProvider reloj)
    {
        _servicio = servicio;
        _porRegistrar = porRegistrar;
        _reloj = reloj;
        _espera = new EsperaAlEscribir(reloj);
        Fechas = new PeriodoElegido(reloj, Periodos.Opciones, Periodo.EsteMes);
        Fechas.Cambio += async (_, _) => await FiltrarAsync();
        Formulario = formulario;
        Formulario.Cambio += async (_, _) => await LeerAsync();
    }

    public event EventHandler? Filtrados;

    public FormularioDeGastoViewModel Formulario { get; }

    public PeriodoElegido Fechas { get; }

    public bool VieneARegistrar { get; private set; }

    [ObservableProperty]
    public partial string Texto { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SinFijos), nameof(SinResultados))]
    public partial IReadOnlyList<object> Fijos { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SinVariables), nameof(SinResultados))]
    public partial IReadOnlyList<FilaDeGasto> Variables { get; private set; } = [];

    [ObservableProperty]
    public partial string Titulo { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Total { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Comparacion { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayGastos))]
    public partial decimal TotalFijos { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayGastos))]
    public partial decimal TotalVariables { get; private set; }

    [ObservableProperty]
    public partial string CuantosFaltan { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string PorQueNoHay { get; private set; } = string.Empty;

    public bool HayGastos => TotalFijos + TotalVariables > 0;

    public bool SinFijos => _cargado && Fijos.Count == 0;

    public bool SinVariables => _cargado && Variables.Count == 0;

    public bool SinResultados => SinFijos && SinVariables;

    public string? AdvertenciaAlSalir => Formulario.AdvertenciaAlSalir;

    private DateOnly Hoy => DateOnly.FromDateTime(_reloj.GetLocalNow().Date);

    public async Task CargarAsync()
    {
        VieneARegistrar = _porRegistrar.Tomar();
        await LeerAsync();
    }

    async partial void OnTextoChanged(string value)
    {
        if (await _espera.EsperarAsync())
        {
            await FiltrarAsync();
        }
    }

    // Los demás renglones siguen activos mientras se atiende uno; si no, el siguiente toque se perdería.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task CorregirAsync(FilaDeGasto? fila) => fila is null ? Task.CompletedTask : Formulario.CorregirAsync(fila.Gasto);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task RegistrarAsync(FilaQueFalta? fila) => fila is null ? Task.CompletedTask : Formulario.ProponerAsync(fila.Fijo);

    private async Task FiltrarAsync()
    {
        if (_cargado)
        {
            Formulario.Aviso.Ocultar();
            await BuscarAsync();
            Filtrados?.Invoke(this, EventArgs.Empty);
        }
    }

    private async Task LeerAsync()
    {
        await Formulario.CargarSugerenciasAsync();
        await BuscarAsync();
    }

    private async Task BuscarAsync()
    {
        int turno = _turnos.Pedir();
        var (periodo, hoy) = (Fechas.Periodo, Hoy);
        var (desde, hasta) = Fechas.Rango;
        var filtro = new FiltroGastos(Texto, desde, hasta);
        bool buscando = !string.IsNullOrWhiteSpace(Texto);

        var encontrados = await _servicio.BuscarAsync(filtro);
        string comparacion = await CompararAsync(periodo, filtro, hoy);
        var faltan = periodo == Periodo.EsteMes && !buscando ? await _servicio.ListarFijosQueFaltanAsync() : [];
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        _cargado = true;
        PorQueNoHay = buscando ? "con esa búsqueda" : "en estas fechas";
        Titulo = Titular(periodo, hoy) + (buscando ? " con esa búsqueda" : string.Empty);
        Comparacion = comparacion;
        Total = FormatoMoneda.Formatear(encontrados.Total);
        TotalFijos = encontrados.TotalFijos;
        TotalVariables = encontrados.TotalVariables;
        var filas = encontrados.Gastos.ToLookup(g => g.Tipo, g => new FilaDeGasto(g, hoy));
        Fijos = [.. filas[TipoGasto.Fijo], .. faltan.Select(f => new FilaQueFalta(f, hoy.AddMonths(-1)))];
        CuantosFaltan = faltan.Count switch { 0 => string.Empty, 1 => "Falta 1", _ => $"Faltan {faltan.Count}" };
        Variables = [.. filas[TipoGasto.Variable]];
        Formulario.Refrescar(encontrados.Gastos);
    }

    private async Task<string> CompararAsync(Periodo periodo, FiltroGastos filtro, DateOnly hoy)
    {
        if (periodo is not (Periodo.EsteMes or Periodo.MesAnterior))
        {
            return string.Empty;
        }

        var mesQueSeVe = periodo == Periodo.EsteMes ? hoy : hoy.AddMonths(-1);
        var (desde, hasta) = Periodos.Resolver(Periodo.MesAnterior, mesQueSeVe, null, null);
        decimal total = (await _servicio.BuscarAsync(filtro with { Desde = desde, Hasta = hasta })).Total;
        string mes = FechasEnTexto.Mes(mesQueSeVe.AddMonths(-1), hoy);
        return $"{mes}{(periodo == Periodo.EsteMes ? " completo" : null)}: {FormatoMoneda.Formatear(total)}";
    }

    private static string Titular(Periodo periodo, DateOnly hoy) => periodo switch
    {
        Periodo.Hoy => "Gastos de hoy",
        Periodo.UltimosSieteDias => "Gastos de los últimos 7 días",
        Periodo.EsteMes => $"Gastos de {FechasEnTexto.NombreDelMes(hoy)}",
        Periodo.MesAnterior => $"Gastos de {FechasEnTexto.NombreDelMes(hoy.AddMonths(-1))}",
        Periodo.UltimosTresMeses => "Gastos de los últimos 3 meses",
        Periodo.EsteAnio => $"Gastos de {hoy.Year}",
        Periodo.Rango => "Gastos de las fechas elegidas",
        _ => "Gastos de todas las fechas",
    };
}
