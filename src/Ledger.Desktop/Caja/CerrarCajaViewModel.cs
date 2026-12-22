using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Caja;
using Ledger.Desktop.Common;
using Ledger.Domain.Caja;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Caja;

public enum CampoDeCierre
{
    // La primera que no se entiende o, si todas se entienden, la primera.
    Casillas,
    Total,
    Nota,
}

// Contar el cajón y cerrar la caja de hoy, o la de otro día que quedó sin cerrar.
public sealed partial class CerrarCajaViewModel : ObservableObject
{
    private const string SinContar = "–";

    private readonly IServicioDeCaja _servicio;
    private readonly TimeProvider _reloj;
    private readonly SegundoToque _segundoToque;
    private DiaDeCaja? _caja;

    // Se mostró como la de hoy: con el programa abierto puede pasar la medianoche.
    private bool _comoLaDeHoy;

    public CerrarCajaViewModel(IServicioDeCaja servicio, TimeProvider reloj)
    {
        _servicio = servicio;
        _reloj = reloj;
        _segundoToque = new SegundoToque(reloj);
        foreach (var casilla in Casillas)
        {
            casilla.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(Denominacion.Cantidad))
                {
                    AlContar();
                }
            };
        }
    }

    public event EventHandler? Cerrada;

    // El dato que no deja cerrar.
    public event EventHandler<CampoDeCierre>? CampoPorEnfocar;

    public Aviso Aviso { get; } = new();

    public IReadOnlyList<Denominacion> Billetes { get; } =
        [.. new[] { 100_000, 50_000, 20_000, 10_000, 5_000, 2_000 }.Select(valor => new Denominacion(valor, esBillete: true))];

    public IReadOnlyList<Denominacion> Monedas { get; } =
        [.. new[] { 1_000, 500, 200, 100, 50 }.Select(valor => new Denominacion(valor, esBillete: false))];

    [ObservableProperty]
    public partial string Dia { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Debe { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial string Pie { get; private set; } = string.Empty;

    // La plata que entró o salió después, si la caja es de otro día; vacío si no hubo.
    [ObservableProperty]
    public partial string EfectivoDespues { get; private set; } = string.Empty;

    // Sin contar billete por billete.
    [ObservableProperty]
    public partial bool SoloElTotal { get; set; }

    [ObservableProperty]
    public partial string Total { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Nota { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool Cerrando { get; private set; }

    public bool SeCerro { get; private set; }

    public string Contado => ValorContado is decimal contado ? FormatoMoneda.FormatearPromedio(contado) : SinContar;

    // Nulo mientras no se haya contado nada, o si algo de lo escrito no se entiende.
    public ResultadoDelConteo? Resultado => Diferencia is { } diferencia ? ResultadoDelConteo.De(diferencia.Valor) : null;

    public bool PideNota => Diferencia is { } diferencia && diferencia != Money.Cero;

    // Nulo si no hay nada que perder.
    public string? AdvertenciaAlCerrar =>
        !SeCerro && (Total.Length > 0 || Nota.Length > 0 || Casillas.Any(c => !c.EstaVacia))
            ? "¿Salir sin cerrar la caja? Lo que contó no se guardará."
            : null;

    // La que se escribió antes de que cuadrara ya no se ve: no se guarda.
    private string? NotaPorGuardar => PideNota ? Nota : null;

    private IEnumerable<Denominacion> Casillas => Billetes.Concat(Monedas);

    private DateOnly Hoy => DateOnly.FromDateTime(_reloj.GetLocalNow().Date);

    private decimal? ValorContado =>
        SoloElTotal ? (FormatoMoneda.TryInterpretar(Total, out decimal total) ? total : null) : SumaDeCasillas;

    private decimal? SumaDeCasillas =>
        Casillas.All(c => c.EstaVacia) || Casillas.Any(c => !c.SeEntiende) ? null : Casillas.Sum(c => c.Subtotal);

    private Money? Diferencia => ValorContado is decimal contado ? _caja?.Cuenta.DiferenciaCon(Money.De(contado)) : null;

    public void Mostrar(DiaDeCaja caja, EstadoDeCaja estado)
    {
        ArgumentNullException.ThrowIfNull(caja);
        ArgumentNullException.ThrowIfNull(estado);
        _caja = caja;
        _comoLaDeHoy = caja.Dia == Hoy;
        Dia = FechasEnTexto.DiaCompleto(caja.Dia, Hoy);
        Debe = FormatoMoneda.FormatearPromedio(caja.Cuenta.Esperado.Valor);
        Pie = _comoLaDeHoy
            ? "Hoy todavía podrá volver a abrirla. Desde mañana ya no se puede cambiar."
            : "Es de un día que ya pasó: al cerrarla no se puede cambiar.";
        EfectivoDespues = _comoLaDeHoy
            ? string.Empty
            : FormatoMoneda.SinPartir(ContarElEfectivoDespues(
                FormatoMoneda.EnPesos(estado.EfectivoDespues), soloDeHoy: estado.EfectivoDespues == estado.EfectivoDeHoy));
        AlContar();
    }

    // Lleva lo contado, para corregirlo a mano. Sin nada contado, el total que se había escrito se queda.
    partial void OnSoloElTotalChanged(bool value)
    {
        if (value && Casillas.Any(c => !c.EstaVacia))
        {
            Total = SumaDeCasillas is decimal suma ? FormatoMoneda.ParaEditar(suma) : string.Empty;
        }

        AlContar();
    }

    partial void OnTotalChanged(string value) => AlContar();

    partial void OnNotaChanged(string value) => Aviso.Ocultar();

    private void AlContar()
    {
        Aviso.Ocultar();
        OnPropertyChanged(nameof(Contado));
        OnPropertyChanged(nameof(Resultado));
        OnPropertyChanged(nameof(PideNota));
    }

    // Con ejecuciones a la vez, el botón no pierde el foco del teclado. La segunda se detiene aquí.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task CerrarAsync()
    {
        if (Cerrando || SeCerro || _segundoToque.PuedeSer || _caja is not { } caja)
        {
            return;
        }

        if (RevisarLoEscrito() is var (deLoEscrito, campo))
        {
            Aviso.MostrarError(deLoEscrito);
            CampoPorEnfocar?.Invoke(this, campo);
            return;
        }

        string? error;
        Cerrando = true;
        try
        {
            error = await CerrarAsync(caja, ValorContado!.Value, NotaPorGuardar);
        }
        finally
        {
            Cerrando = false;
        }

        if (error is null)
        {
            SeCerro = true;
            Cerrada?.Invoke(this, EventArgs.Empty);
            return;
        }

        Aviso.MostrarError(error);
        if (SoloElTotal)
        {
            // Después de reactivar los campos: uno desactivado no recibe el foco.
            CampoPorEnfocar?.Invoke(this, CampoDeCierre.Total);
        }
    }

    // Nulo si quedó cerrada. Con la cuenta o el día cambiados se vuelve a leer y no se cierra: primero hay que verlos.
    private async Task<string?> CerrarAsync(DiaDeCaja caja, decimal contado, string? nota)
    {
        if (_comoLaDeHoy && caja.Dia != Hoy)
        {
            await ReleerAsync(caja.Id);
            return "Ya es otro día: al cerrarla no se podrá cambiar. Revise y ciérrela otra vez.";
        }

        var resultado = await _servicio.CerrarAsync(caja.Id, caja.Cuenta.Esperado.Valor, contado, nota);
        if (resultado.Error == ServicioDeCaja.CambioLoEsperado)
        {
            await ReleerAsync(caja.Id);
        }

        return resultado.Error;
    }

    private async Task ReleerAsync(Guid id)
    {
        var estado = await _servicio.ObtenerAsync();
        if (new[] { estado.DeHoy, estado.SinCerrar }.FirstOrDefault(c => c?.Id == id) is { } caja)
        {
            Mostrar(caja, estado);
        }

        // El segundo toque de un doble clic la cerraría con una cuenta que nadie alcanzó a ver.
        _segundoToque.AnotarGuardado();
    }

    // Lo que no deja cerrar y dónde se corrige.
    private (string Error, CampoDeCierre Campo)? RevisarLoEscrito() =>
        Diferencia is { } diferencia
            ? CajaDiaria.RevisarNota(NotaPorGuardar, diferencia).Error is { } error ? (error, CampoDeCierre.Nota) : null
        : SoloElTotal
            ? ("Escriba cuánto contó, por ejemplo 428.000. Si el cajón está vacío, escriba 0.", CampoDeCierre.Total)
        : (Casillas.FirstOrDefault(c => !c.SeEntiende)?.CantidadMalEscrita
            ?? "Cuente lo que hay en el cajón. Si está vacío, escriba 0 en una casilla.", CampoDeCierre.Casillas);

    private static string ContarElEfectivoDespues(decimal efectivo, bool soloDeHoy) => efectivo switch
    {
        > 0m when soloDeHoy =>
            $"Hoy ya entraron {FormatoMoneda.Formatear(efectivo)} en efectivo. No los cuente: son de la caja de hoy.",
        > 0m => $"Después de ese día entraron {FormatoMoneda.Formatear(efectivo)} en efectivo. "
            + "No los cuente: no son de esta caja.",
        < 0m => $"Después de ese día salieron {FormatoMoneda.Formatear(-efectivo)} en efectivo. Súmelos a lo que cuente.",
        _ => string.Empty,
    };
}
