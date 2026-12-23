using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Caja;
using Ledger.Desktop.Common;
using Microsoft.Extensions.Logging;

namespace Ledger.Desktop.Caja;

// Con la primera venta del día, si no hay caja: abrirla y cobrar, o cobrar sin abrirla.
public sealed partial class AbrirAntesDeCobrarViewModel(
    IServicioDeCaja servicio, ILogger<AbrirAntesDeCobrarViewModel> logger) : ObservableObject
{
    private bool _seCerro;

    public event EventHandler? Decidida;

    // No se abrió con lo escrito: la ventana lleva el cursor ahí.
    public event EventHandler? BasePorCorregir;

    public Aviso Aviso { get; } = new();

    // Con cuánta plata empieza hoy.
    [ObservableProperty]
    public partial string Base { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EfectivoPrevio { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool Abriendo { get; private set; }

    // Cerrar la ventana sin responder cancela el cobro.
    public AntesDeCobrar Decision { get; private set; } = AntesDeCobrar.Cancelar;

    // Revisar: falso si la venta no se puede registrar; ya lo dijo, y no se cobra. Mostrar: abre la ventana y vuelve cuando se
    // cierra. Si no hay que preguntar, no se llama a ninguna de las dos.
    public async Task<AntesDeCobrar> PreguntarAsync(Func<Task<bool>> revisar, Action mostrar)
    {
        ArgumentNullException.ThrowIfNull(revisar);
        ArgumentNullException.ThrowIfNull(mostrar);
        if (!await HayQuePreguntarAsync())
        {
            return AntesDeCobrar.Cobrar;
        }

        return await revisar() ? await MostrarAsync(mostrar) : AntesDeCobrar.Cancelar;
    }

    // La persona cerró la ventana: desde aquí, Decision es lo que respondió.
    public void AlCerrar() => _seCerro = true;

    partial void OnBaseChanged(string value) => Aviso.Ocultar();

    // Con ejecuciones a la vez, el botón no pierde el foco del teclado. La segunda se detiene aquí.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task AbrirYCobrarAsync()
    {
        if (Abriendo || Decision == AntesDeCobrar.Cobrar)
        {
            return;
        }

        if (!FormatoMoneda.TryInterpretar(Base, out decimal baseInicial))
        {
            Aviso.MostrarError(PlataParaEmpezar.NoEntendida);
            BasePorCorregir?.Invoke(this, EventArgs.Empty);
            return;
        }

        bool abierta = false;
        Abriendo = true;
        try
        {
            var resultado = await servicio.AbrirAsync(baseInicial);
            abierta = resultado.EsExitoso;
            if (!abierta)
            {
                Aviso.MostrarError(resultado.Error!);
            }
        }
        finally
        {
            Abriendo = false;
            if (!abierta)
            {
                // Después de reactivar el campo: desactivado no recibe el foco.
                BasePorCorregir?.Invoke(this, EventArgs.Empty);
            }
        }

        if (abierta)
        {
            Cobrar();
        }
    }

    [RelayCommand]
    private void CobrarSinAbrir()
    {
        if (!Abriendo && Decision != AntesDeCobrar.Cobrar)
        {
            Cobrar();
        }
    }

    private void Cobrar()
    {
        Decision = AntesDeCobrar.Cobrar;
        Decidida?.Invoke(this, EventArgs.Empty);
    }

    // Una falla de la caja no impide vender.
    private async Task<bool> HayQuePreguntarAsync()
    {
        try
        {
            return await servicio.EsPrimeraVentaSinCajaAsync();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            LogSinPregunta(logger, ex);
            return false;
        }
    }

    private async Task<AntesDeCobrar> MostrarAsync(Action mostrar)
    {
        try
        {
            var estado = await servicio.ObtenerAsync();
            Base = PlataParaEmpezar.Proponer(estado);
            EfectivoPrevio = PlataParaEmpezar.ContarElEfectivoPrevio(estado);
            mostrar();
            return Decision;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            if (_seCerro)
            {
                LogDespuesDeResponder(logger, ex);
                return Decision;
            }

            LogSinPregunta(logger, ex);
            return AntesDeCobrar.Cobrar;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "No se pudo preguntar por la caja; se cobró sin preguntar")]
    private static partial void LogSinPregunta(ILogger logger, Exception excepcion);

    [LoggerMessage(Level = LogLevel.Error, Message = "Falló la pregunta por la caja ya respondida; se hizo lo que se respondió")]
    private static partial void LogDespuesDeResponder(ILogger logger, Exception excepcion);
}
