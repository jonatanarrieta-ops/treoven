using CommunityToolkit.Mvvm.ComponentModel;

namespace Ivranoq.Desktop.Common;

public sealed partial class PeriodoElegido : ObservableObject
{
    private const int PrimerAnio = 2000;
    private const int UltimoAnio = 2100;

    private readonly TimeProvider _reloj;
    private (DateOnly? Desde, DateOnly? Hasta) _rangoAnterior;
    private bool _sinAvisar;

    public PeriodoElegido(TimeProvider reloj, IReadOnlyList<OpcionDePeriodo> opciones, Periodo inicial)
    {
        ArgumentNullException.ThrowIfNull(reloj);
        ArgumentNullException.ThrowIfNull(opciones);

        _reloj = reloj;
        Opciones = opciones;
        var hoy = Hoy;
        ElegirRango(new DateOnly(hoy.Year, hoy.Month, 1), hoy, inicial);
    }

    public event EventHandler? Cambio;

    public IReadOnlyList<OpcionDePeriodo> Opciones { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EligeFechas))]
    public partial OpcionDePeriodo? Seleccionado { get; set; }

    [ObservableProperty]
    public partial DateTime? Desde { get; set; }

    [ObservableProperty]
    public partial DateTime? Hasta { get; set; }

    [ObservableProperty]
    public partial string Advertencia { get; private set; } = string.Empty;

    // Va aparte de Seleccionado, que la lista desplegable deja nulo al soltarse de la pantalla.
    public Periodo Periodo { get; private set; }

    public bool EligeFechas => Periodo == Periodo.Rango;

    public (DateOnly? Desde, DateOnly? Hasta) Rango
    {
        get
        {
            var (desde, hasta) = Periodos.Resolver(Periodo, Hoy, Dia(Desde), Dia(Hasta));
            return desde > hasta ? (hasta, desde) : (desde, hasta);
        }
    }

    private DateOnly Hoy => DateOnly.FromDateTime(_reloj.GetLocalNow().Date);

    // Se quita antes para que la segunda equivocación también avise.
    public void AvisarFechaNoEntendida()
    {
        Advertencia = string.Empty;
        Advertencia = FechasEnTexto.NoEntendida;
    }

    public void Elegir(Periodo periodo) =>
        SinAvisar(() => Seleccionado = Opciones.First(o => o.Periodo == periodo));

    public void ElegirRango(DateOnly desde, DateOnly hasta) => ElegirRango(desde, hasta, Periodo.Rango);

    // Se calcula aquí y no al elegir el periodo, porque "Este mes" es otro rango al pasar de mes.
    partial void OnSeleccionadoChanging(OpcionDePeriodo? value) => _rangoAnterior = Rango;

    partial void OnDesdeChanging(DateTime? value) => _rangoAnterior = Rango;

    partial void OnHastaChanging(DateTime? value) => _rangoAnterior = Rango;

    partial void OnSeleccionadoChanged(OpcionDePeriodo? value)
    {
        Periodo = value?.Periodo ?? Periodo;
        Advertencia = string.Empty;
        AvisarSiCambio();
    }

    partial void OnDesdeChanged(DateTime? oldValue, DateTime? newValue) =>
        AceptarODevolver(newValue, () => Desde = oldValue);

    partial void OnHastaChanged(DateTime? oldValue, DateTime? newValue) =>
        AceptarODevolver(newValue, () => Hasta = oldValue);

    private static DateOnly? Dia(DateTime? fecha) => fecha is DateTime f ? DateOnly.FromDateTime(f) : null;

    private void ElegirRango(DateOnly desde, DateOnly hasta, Periodo periodo) => SinAvisar(() =>
    {
        Desde = desde.ToDateTime(TimeOnly.MinValue);
        Hasta = hasta.ToDateTime(TimeOnly.MinValue);
        Elegir(periodo);
    });

    // Un año mal escrito, como 0202, rompería los cálculos o pediría miles de barras en las gráficas.
    private void AceptarODevolver(DateTime? fecha, Action devolver)
    {
        if (fecha is { Year: < PrimerAnio or > UltimoAnio })
        {
            SinAvisar(devolver);
            AvisarFechaNoEntendida();
            return;
        }

        Advertencia = string.Empty;
        AvisarSiCambio();
    }

    private void SinAvisar(Action cambio)
    {
        bool antes = _sinAvisar;
        _sinAvisar = true;
        cambio();
        _sinAvisar = antes;
    }

    private void AvisarSiCambio()
    {
        if (!_sinAvisar && Rango != _rangoAnterior)
        {
            Cambio?.Invoke(this, EventArgs.Empty);
        }
    }
}
