using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Caja;
using Ledger.Desktop.Common;
using Ledger.Desktop.Shell;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Caja;

public enum VistaDeCaja
{
    Cargando,
    SinCerrar,
    SinAbrir,
    Abierta,
    Cerrada,
}

// La caja de hoy: se ve una de sus cuatro vistas, según cómo esté.
public sealed partial class CajaViewModel(
    IServicioDeCaja servicio, IVentanasDeCaja ventanas, IDialogos dialogos, INavegador navegador, TimeProvider reloj)
    : ObservableObject
{
    // Los que se reconocen sin decir el mes.
    private const int DiasQueSeRevisan = FechasEnTexto.CuatroSemanas - 1;

    private readonly TurnoDeConsulta _turnos = new();
    private EstadoDeCaja? _estado;
    private string _basePropuesta = string.Empty;
    private bool _ocupado;

    // Lo escrito no se entiende: la página lleva el cursor ahí.
    public event EventHandler? BasePorCorregir;

    public Aviso Aviso { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstaSinCerrar), nameof(EstaSinAbrir), nameof(EstaAbierta), nameof(EstaCerrada))]
    [NotifyPropertyChangedFor(nameof(PreguntaLaBase), nameof(MuestraLosUltimosDias))]
    public partial VistaDeCaja Vista { get; private set; }

    [ObservableProperty]
    public partial string Subtitulo { get; private set; } = string.Empty;

    // Con cuánta plata empieza hoy.
    [ObservableProperty]
    public partial string Base { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Indicacion { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string ConCuantoEmpezo { get; private set; } = string.Empty;

    // La plata que ya entró o salió hoy, sin caja; vacío si no hubo.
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

    // Con el programa abierto pasó la medianoche: la caja que se ve ya no es la de hoy.
    public async Task RevisarElDiaAsync()
    {
        if (!_ocupado && EsOtroDia)
        {
            Aviso.Ocultar();
            await LeerAsync();
        }
    }

    partial void OnBaseChanged(string value) => Aviso.Ocultar();

    // Los botones siguen activos mientras se atiende uno, para no perder el foco del teclado: el segundo toque lo detiene
    // HacerAsync.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task AbrirAsync() => HacerAsync(VistaDeCaja.SinAbrir, async () =>
    {
        if (!FormatoMoneda.TryInterpretar(Base, out decimal baseInicial))
        {
            Aviso.MostrarError("Escriba con cuánta plata empieza, por ejemplo 100.000. Si el cajón está vacío, escriba 0.");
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

    [RelayCommand]
    private void VerDiasAnteriores() => navegador.IrA(typeof(DiasDeCajaPage));

    // Una sola a la vez, y solo desde su vista: un doble clic no abre dos cajas ni registra dos movimientos. Pase lo que
    // pase, al final se vuelve a leer cómo quedó la caja.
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

        // De última: al cambiar de vista, lo que se ve ya es lo nuevo.
        Vista = vista;
    }

    private static VistaDeCaja Elegir(EstadoDeCaja estado) =>
        estado.SinCerrar is not null ? VistaDeCaja.SinCerrar
        : estado.DeHoy is null ? VistaDeCaja.SinAbrir
        : estado.DeHoy.Cerrada is null ? VistaDeCaja.Abierta
        : VistaDeCaja.Cerrada;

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
        EfectivoPrevio = FormatoMoneda.SinPartir(ContarElEfectivoPrevio(FormatoMoneda.EnPesos(estado.EfectivoDeHoy)));
        ProponerLaBase(estado.BaseSugerida);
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

    // Lo que ya se escribió no se cambia por volver a leer.
    private void ProponerLaBase(decimal? sugerida)
    {
        if (Base == _basePropuesta)
        {
            Base = _basePropuesta = sugerida is decimal valor ? FormatoMoneda.ParaEditar(valor) : string.Empty;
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

    private static string ContarElEfectivoPrevio(decimal efectivo) => efectivo switch
    {
        > 0m => $"Hoy ya entraron {FormatoMoneda.Formatear(efectivo)} en efectivo. "
            + "Al abrir la caja quedan incluidos: no los cuente aquí.",
        < 0m => $"Hoy ya salieron {FormatoMoneda.Formatear(-efectivo)} en efectivo. "
            + "Al abrir la caja quedan incluidos: súmelos a lo que cuente.",
        _ => string.Empty,
    };
}
