using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Caja;
using Ledger.Desktop.Common;
using Ledger.Desktop.Shell;

namespace Ledger.Desktop.Caja;

// Los días anteriores, agrupados por mes, y la cuenta del elegido.
public sealed partial class DiasDeCajaViewModel : ObservableObject
{
    private readonly IServicioDeCaja _servicio;
    private readonly INavegador _navegador;
    private readonly CierreEnPdf _pdf;
    private readonly TimeProvider _reloj;
    private readonly TurnoDeConsulta _turnos = new();
    private bool _guardando;
    private DateOnly? _diaLeido;

    public DiasDeCajaViewModel(IServicioDeCaja servicio, INavegador navegador, CierreEnPdf pdf, TimeProvider reloj)
    {
        _servicio = servicio;
        _navegador = navegador;
        _pdf = pdf;
        _reloj = reloj;
        Fechas = new PeriodoElegido(reloj, Periodos.Opciones, Periodo.UltimosTresMeses);
        Fechas.Cambio += async (_, _) => await CargarAsync();
    }

    public Aviso Aviso { get; } = new();

    public PeriodoElegido Fechas { get; }

    public ObservableCollection<FilaDeDia> Dias { get; } = [];

    [ObservableProperty]
    public partial FilaDeDia? Elegido { get; set; }

    // Falso mientras se leen.
    [ObservableProperty]
    public partial bool SinDias { get; private set; }

    [ObservableProperty]
    public partial string PorQueNoHay { get; private set; } = string.Empty;

    private DateOnly Hoy => DateOnly.FromDateTime(_reloj.GetLocalNow().Date);

    public async Task CargarAsync()
    {
        int turno = _turnos.Pedir();
        var hoy = Hoy;
        var (desde, hasta) = Fechas.Rango;
        var dias = await LeerAsync(desde, hasta);
        bool hayEnOtrasFechas = dias.Count == 0 && (await LeerAsync(null, null)).Count > 0;
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        _diaLeido = hoy;

        // Al reemplazar las filas, la lista suelta la elegida.
        var elegido = Elegido?.Dia;
        Dias.Reemplazar(dias);
        Elegido = Dias.FirstOrDefault(d => d.Dia == elegido) ?? Dias.FirstOrDefault();
        PorQueNoHay = hayEnOtrasFechas
            ? "No hay cajas en estas fechas."
            : "Todavía no hay cajas cerradas. Cuando cierre la primera, aquí verá si cuadró cada día.";
        SinDias = Dias.Count == 0;
    }

    // Con el programa abierto pasó la medianoche: la caja de ayer ya va en la lista. Verdadero si se volvió a leer.
    public async Task<bool> RevisarElDiaAsync()
    {
        if (_diaLeido is null || _diaLeido == Hoy)
        {
            return false;
        }

        await CargarAsync();
        return true;
    }

    // Con ejecuciones a la vez, el botón no pierde el foco del teclado. La segunda se detiene aquí: un clic, un archivo.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task GuardarEnPdfAsync()
    {
        if (_guardando || Elegido?.Cuenta.Cierre is not { } cierre)
        {
            return;
        }

        _guardando = true;
        try
        {
            Aviso.Ocultar();
            await _pdf.GuardarAsync(cierre, Aviso);
        }
        finally
        {
            _guardando = false;
        }
    }

    [RelayCommand]
    private void Volver() => _navegador.IrA(typeof(CajaPage));

    private async Task<IReadOnlyList<FilaDeDia>> LeerAsync(DateOnly? desde, DateOnly? hasta) =>
        FilaDeDia.De(await _servicio.ListarAsync(desde, hasta), Hoy);
}
