using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Caja;
using Ledger.Desktop.Common;
using Ledger.Domain.Caja;

namespace Ledger.Desktop.Caja;

public enum CampoDeMover
{
    Valor,
    Motivo,
}

public sealed partial class MoverPlataViewModel(IServicioDeCaja servicio) : ObservableObject
{
    private static readonly string[] AlMeter = ["Sencillo para dar vueltas"];
    private static readonly string[] AlSacar = ["Consignación en el banco", "Pago a un proveedor"];

    private IReadOnlyList<string> _motivosAlMeter = AlMeter;
    private IReadOnlyList<string> _motivosAlSacar = AlSacar;

    public event EventHandler? Registrada;

    public event EventHandler<CampoDeMover>? CampoPorEnfocar;

    public Aviso Aviso { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Queda), nameof(TextoDeRegistrar))]
    public partial bool EsEntrada { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Queda), nameof(TextoDeRegistrar))]
    public partial string Valor { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Motivo { get; set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<string> Motivos { get; private set; } = AlSacar;

    [ObservableProperty]
    public partial bool Registrando { get; private set; }

    public bool SeRegistro { get; private set; }

    public string Queda => FormatoMoneda.SinPartir(ValorEscrito is decimal valor
        ? $"En el cajón quedarían {FormatoMoneda.FormatearPromedio(EsEntrada ? Esperado + valor : Esperado - valor)}."
        : $"En el cajón debe haber {FormatoMoneda.FormatearPromedio(Esperado)}.");

    public string TextoDeRegistrar =>
        (EsEntrada ? "Meter" : "Sacar") + (ValorEscrito is decimal valor ? $" {FormatoMoneda.Formatear(valor)}" : string.Empty);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Queda))]
    private partial decimal Esperado { get; set; }

    private decimal? ValorEscrito => FormatoMoneda.TryInterpretar(Valor, out decimal valor) ? valor : null;

    public async Task CargarAsync(decimal esperado)
    {
        Esperado = esperado;
        var hechos = (await servicio.ObtenerAsync()).Hechos;
        _motivosAlMeter = [.. AlMeter.Union(Usados(RubroDeCaja.Entradas))];
        _motivosAlSacar = [.. AlSacar.Union(Usados(RubroDeCaja.Retiros))];
        Motivos = EsEntrada ? _motivosAlMeter : _motivosAlSacar;

        IEnumerable<string> Usados(RubroDeCaja rubro) => hechos.Where(h => h.Rubro == rubro).Select(h => h.Detalle).OfType<string>();
    }

    // Se vuelve a poner después de cambiar la lista: la desplegable borra su texto cuando le cambian las opciones.
    partial void OnEsEntradaChanged(bool value)
    {
        Aviso.Ocultar();
        string motivo = Motivos.Contains(Motivo) ? string.Empty : Motivo;
        Motivos = value ? _motivosAlMeter : _motivosAlSacar;
        Motivo = motivo;
    }

    partial void OnValorChanged(string value) => Aviso.Ocultar();

    partial void OnMotivoChanged(string value) => Aviso.Ocultar();

    // Con ejecuciones a la vez, el botón no pierde el foco del teclado.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task RegistrarAsync()
    {
        if (Registrando || SeRegistro)
        {
            return;
        }

        if (RevisarLoEscrito() is var (error, campo))
        {
            Aviso.MostrarError(error);
            CampoPorEnfocar?.Invoke(this, campo);
            return;
        }

        decimal valor = ValorEscrito!.Value;
        Registrando = true;
        try
        {
            var tipo = EsEntrada ? TipoDeMovimientoDeCaja.Entrada : TipoDeMovimientoDeCaja.Retiro;
            var resultado = await servicio.MoverAsync(tipo, valor, Motivo);
            SeRegistro = resultado.EsExitoso;
            if (!SeRegistro)
            {
                Aviso.MostrarError(resultado.Error!);
            }
        }
        finally
        {
            Registrando = false;
            if (!SeRegistro)
            {
                // Después de reactivar los campos: uno desactivado no recibe el foco.
                CampoPorEnfocar?.Invoke(this, CampoDeMover.Valor);
            }
        }

        if (SeRegistro)
        {
            Registrada?.Invoke(this, EventArgs.Empty);
        }
    }

    private (string Error, CampoDeMover Campo)? RevisarLoEscrito() =>
        ValorEscrito is null ? ("Escriba el valor, por ejemplo 50.000.", CampoDeMover.Valor)
        : MovimientoDeCaja.RevisarMotivo(Motivo).Error is { } delMotivo ? (delMotivo, CampoDeMover.Motivo)
        : null;
}
