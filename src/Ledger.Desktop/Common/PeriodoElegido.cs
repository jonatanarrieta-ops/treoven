using CommunityToolkit.Mvvm.ComponentModel;

namespace Ledger.Desktop.Common;

// El periodo de una lista: la opción elegida, las dos fechas a mano y a qué rango equivalen.
public sealed partial class PeriodoElegido : ObservableObject
{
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

    // Solo si cambia el rango que resulta.
    public event EventHandler? Cambio;

    public IReadOnlyList<OpcionDePeriodo> Opciones { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EligeFechas))]
    public partial OpcionDePeriodo? Seleccionado { get; set; }

    [ObservableProperty]
    public partial DateTime? Desde { get; set; }

    [ObservableProperty]
    public partial DateTime? Hasta { get; set; }

    // Aparte de Seleccionado, que la lista desplegable deja nulo al soltarse de la pantalla.
    public Periodo Periodo { get; private set; }

    public bool EligeFechas => Periodo == Periodo.Rango;

    // Siempre en orden, aunque las dos fechas se hayan escrito al revés.
    public (DateOnly? Desde, DateOnly? Hasta) Rango
    {
        get
        {
            var (desde, hasta) = Periodos.Resolver(Periodo, Hoy, Dia(Desde), Dia(Hasta));
            return desde > hasta ? (hasta, desde) : (desde, hasta);
        }
    }

    private DateOnly Hoy => DateOnly.FromDateTime(_reloj.GetLocalNow().Date);

    public void Elegir(Periodo periodo) =>
        SinAvisar(() => Seleccionado = Opciones.First(o => o.Periodo == periodo));

    public void ElegirRango(DateOnly desde, DateOnly hasta) => ElegirRango(desde, hasta, Periodo.Rango);

    // El rango de antes se calcula justo antes de cambiar y no se guarda: el de "Este mes" es otro al pasar de mes.
    partial void OnSeleccionadoChanging(OpcionDePeriodo? value) => _rangoAnterior = Rango;

    partial void OnDesdeChanging(DateTime? value) => _rangoAnterior = Rango;

    partial void OnHastaChanging(DateTime? value) => _rangoAnterior = Rango;

    // Nulo solo lo escribe la lista desplegable al soltarse de la pantalla: el periodo sigue siendo el que era.
    partial void OnSeleccionadoChanged(OpcionDePeriodo? value)
    {
        Periodo = value?.Periodo ?? Periodo;
        AvisarSiCambio();
    }

    partial void OnDesdeChanged(DateTime? value) => AvisarSiCambio();

    partial void OnHastaChanged(DateTime? value) => AvisarSiCambio();

    private static DateOnly? Dia(DateTime? fecha) => fecha is DateTime f ? DateOnly.FromDateTime(f) : null;

    private void ElegirRango(DateOnly desde, DateOnly hasta, Periodo periodo) => SinAvisar(() =>
    {
        Desde = desde.ToDateTime(TimeOnly.MinValue);
        Hasta = hasta.ToDateTime(TimeOnly.MinValue);
        Elegir(periodo);
    });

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
