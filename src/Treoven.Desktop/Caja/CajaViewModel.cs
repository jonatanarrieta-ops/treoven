using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Treoven.Application.Caja;
using Treoven.Desktop.Common;
using Treoven.Desktop.Shell;
using Treoven.Domain.Common;

namespace Treoven.Desktop.Caja;

public enum VistaDeCaja
{
    Cargando,
    SinCerrar,
    SinAbrir,
    Abierta,
    Cerrada,
}

public sealed partial class CajaViewModel(
    IServicioDeCaja servicio,
    IVentanasDeCaja ventanas,
    IDialogos dialogos,
    INavegador navegador,
    CierreEnPdf pdf,
    TimeProvider reloj)
    : ObservableObject
{
    private const int DiasQueSeRevisan = FechasEnTexto.CuatroSemanas - 1;

    private readonly TurnoDeConsulta _turnos = new();
    private EstadoDeCaja? _estado;
    private string _basePropuesta = string.Empty;
    private bool _ocupado;

    public event EventHandler? BasePorCorregir;

    public Aviso Aviso { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstaSinCerrar), nameof(EstaSinAbrir), nameof(EstaAbierta), nameof(EstaCerrada))]
    [NotifyPropertyChangedFor(nameof(PreguntaLaBase), nameof(MuestraLosUltimosDias))]
    public partial VistaDeCaja Vista { get; private set; }

    [ObservableProperty]
    public partial string Subtitulo { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Base { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Indicacion { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ConCuantoEmpezo { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string EfectivoPrevio { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string TituloDeLaSinCerrar { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string QueHacerConLaSinCerrar { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string TextoDeCerrarLaPendiente { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SinUltimosDias))]
    public partial IReadOnlyList<UltimoDia> UltimosDias { get; private set; } = [];

    [ObservableProperty]
    public partial string Esperado { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<FilaDeCuenta> Cuenta { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayOtrosPagos))]
    public partial IReadOnlyList<FilaDeCuenta> OtrosPagos { get; private set; } = [];

    [ObservableProperty]
    public partial string TotalDeOtrosPagos { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<FilaDeHecho> Hechos { get; private set; } = [];

    [ObservableProperty]
    public partial ResultadoDelCierre? Cierre { get; private set; }

    public bool EstaSinCerrar => Vista == VistaDeCaja.SinCerrar;

    public bool EstaSinAbrir => Vista == VistaDeCaja.SinAbrir;

    public bool EstaAbierta => Vista == VistaDeCaja.Abierta;

    public bool EstaCerrada => Vista == VistaDeCaja.Cerrada;

    public bool PreguntaLaBase => EstaSinAbrir || EstaSinCerrar;

    public bool MuestraLosUltimosDias => PreguntaLaBase || EstaCerrada;

    public bool SinUltimosDias => UltimosDias.Count == 0;

    public bool HayOtrosPagos => OtrosPagos.Count > 0;

    private DateOnly Hoy => DateOnly.FromDateTime(reloj.GetLocalNow().Date);

    private bool EsOtroDia => _estado is { } estado && estado.Hoy != Hoy;

    public Task CargarAsync() => LeerAsync();

    // Con el programa abierto pudo pasar la medianoche, y la caja que se ve sería la de ayer.
    public async Task RevisarElDiaAsync()
    {
        if (!_ocupado && EsOtroDia)
        {
            Aviso.Ocultar();
            await LeerAsync();
        }
    }

    partial void OnBaseChanged(string value) => Aviso.Ocultar();

    // Los botones siguen activos para no perder el foco del teclado. HacerAsync detiene el segundo toque.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task AbrirAsync() => HacerAsync(VistaDeCaja.SinAbrir, async () =>
    {
        if (!FormatoMoneda.TryInterpretar(Base, out decimal baseInicial))
        {
            Aviso.MostrarError(PlataParaEmpezar.NoEntendida);
            BasePorCorregir?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (Mostrar(await servicio.AbrirAsync(baseInicial)))
        {
            // Mañana se vuelve a proponer la de la última caja, y no lo que se escribió hoy.
            Base = _basePropuesta = string.Empty;
        }
    });

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task MoverPlataAsync() => HacerAsync(
        VistaDeCaja.Abierta, () => ventanas.MoverPlataAsync(_estado!.DeHoy!.Cuenta.Esperado.Valor));

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task CerrarAsync() => HacerAsync(
        VistaDeCaja.Abierta, () => ventanas.CerrarAsync(_estado!.DeHoy!, _estado));

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task CerrarLaPendienteAsync() => HacerAsync(
        VistaDeCaja.SinCerrar, () => ventanas.CerrarAsync(_estado!.SinCerrar!, _estado));

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ReabrirAsync() => HacerAsync(VistaDeCaja.Cerrada, async () =>
    {
        if (await dialogos.ConfirmarAsync(
                "Volver a abrir la caja",
                "Se borran lo que contó y la nota. Para cerrarla tendrá que contar otra vez.",
                "Volver a abrir"))
        {
            Mostrar(await servicio.ReabrirAsync());
        }
    });

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task GuardarEnPdfAsync() => HacerAsync(VistaDeCaja.Cerrada, () => pdf.GuardarAsync(_estado!.DeHoy!, Aviso));

    [RelayCommand]
    private void VerDiasAnteriores() => navegador.IrA(typeof(DiasDeCajaPage));

    // Corre una sola a la vez y solo desde su vista, para que un doble clic no abra dos cajas ni registre dos movimientos.
    private async Task HacerAsync(VistaDeCaja desde, Func<Task> operacion)
    {
        if (_ocupado)
        {
            return;
        }

        _ocupado = true;
        try
        {
            if (EsOtroDia)
            {
                await LeerAsync();
            }

            if (Vista != desde)
            {
                return;
            }

            Aviso.Ocultar();
            try
            {
                await operacion();
            }
            finally
            {
                await LeerAsync();
            }
        }
        finally
        {
            _ocupado = false;
        }
    }

    private bool Mostrar(Resultado resultado)
    {
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
        }

        return resultado.EsExitoso;
    }

    private async Task LeerAsync()
    {
        int turno = _turnos.Pedir();
        var estado = await servicio.ObtenerAsync();
        var vista = Elegir(estado);
        var historial = vista == VistaDeCaja.Abierta
            ? null
            : await servicio.ListarAsync(estado.Hoy.AddDays(-DiasQueSeRevisan), estado.Hoy.AddDays(-1));
        if (!_turnos.EsVigente(turno))
        {
            return;
        }

        _estado = estado;
        if (historial is null)
        {
            MostrarAbierta(estado, estado.DeHoy!);
        }
        else
        {
            MostrarLosDemasDias(estado, historial);
        }

        Subtitulo = Titular(estado);
        Cierre = vista == VistaDeCaja.Cerrada ? ResultadoDelCierre.De(estado.DeHoy!) : null;

        // Va al final para que la vista nueva no se dibuje con los datos anteriores.
        Vista = vista;
    }

    public static VistaDeCaja Elegir(EstadoDeCaja estado)
    {
        ArgumentNullException.ThrowIfNull(estado);
        return estado.SinCerrar is not null ? VistaDeCaja.SinCerrar
            : estado.DeHoy is null ? VistaDeCaja.SinAbrir
            : estado.DeHoy.Cerrada is null ? VistaDeCaja.Abierta
            : VistaDeCaja.Cerrada;
    }

    private static string Titular(EstadoDeCaja estado)
    {
        string hoy = FechasEnTexto.DiaCompleto(estado.Hoy, estado.Hoy);
        return estado.DeHoy switch
        {
            null => $"{hoy}, sin abrir",
            { Cerrada: DateTime cerrada } => $"{hoy}, cerrada a las {FechasEnTexto.Hora(cerrada)}",
            { } abierta => $"Abierta hoy a las {FechasEnTexto.Hora(abierta.Abierta)}",
        };
    }

    private void MostrarAbierta(EstadoDeCaja estado, DiaDeCaja caja)
    {
        Esperado = FormatoMoneda.FormatearPromedio(caja.Cuenta.Esperado.Valor);
        Cuenta = FilaDeCuenta.De(caja.Cuenta, estado.Hechos);
        Hechos = FilaDeHecho.De(caja, estado.Hechos);
        OtrosPagos = [.. estado.OtrosPagos.Select(FilaDeCuenta.De)];
        TotalDeOtrosPagos = FormatoMoneda.FormatearPromedio(estado.OtrosPagos.Sum(p => p.Valor));
    }

    private void MostrarLosDemasDias(EstadoDeCaja estado, HistorialDeCaja historial)
    {
        UltimosDias = UltimoDia.De(historial, estado.Hoy, estado.SinCerrar?.Dia);
        ConCuantoEmpezo = FormatoMoneda.SinPartir(ContarLaBaseAnterior(estado, historial));
        EfectivoPrevio = PlataParaEmpezar.ContarElEfectivoPrevio(estado);
        ProponerLaBase(estado);
        if (estado.SinCerrar is not { } sinCerrar)
        {
            Indicacion = "Cuente lo que hay en el cajón para dar vueltas.";
            return;
        }

        string dia = FechasEnTexto.DiaEnFrase(sinCerrar.Dia, estado.Hoy);
        Indicacion = $"Primero cierre la caja del {dia}. Mientras tanto puede seguir vendiendo.";
        TextoDeCerrarLaPendiente = $"Cerrar la del {FechasEnTexto.NombreDelDia(sinCerrar.Dia)}";
        TituloDeLaSinCerrar = $"La caja del {dia} quedó sin cerrar";
        QueHacerConLaSinCerrar = FormatoMoneda.SinPartir(
            $"Debía haber {FormatoMoneda.FormatearPromedio(sinCerrar.Cuenta.Esperado.Valor)}. "
            + "Cuente el cajón y ciérrela para poder abrir la de hoy.");
    }

    // Volver a leer no cambia lo que ya se escribió.
    private void ProponerLaBase(EstadoDeCaja estado)
    {
        if (Base == _basePropuesta)
        {
            Base = _basePropuesta = PlataParaEmpezar.Proponer(estado);
        }
    }

    private static string ContarLaBaseAnterior(EstadoDeCaja estado, HistorialDeCaja historial)
    {
        if (estado.BaseSugerida is not decimal valor)
        {
            return string.Empty;
        }

        string cuando = historial.Dias.Count == 0 ? "La última vez"
            : historial.Dias[0].Dia == estado.Hoy.AddDays(-1) ? "Ayer"
            : $"El {FechasEnTexto.DiaEnFrase(historial.Dias[0].Dia, estado.Hoy)}";
        return $"{cuando} empezó con {FormatoMoneda.Formatear(valor)}.";
    }
}
