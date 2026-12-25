using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Caja;
using Ledger.Desktop.Common;
using Microsoft.Extensions.Logging;

namespace Ledger.Desktop.Caja;

public sealed partial class AbrirAntesDeCobrarViewModel(
    IServicioDeCaja servicio, ILogger<AbrirAntesDeCobrarViewModel> logger) : ObservableObject
{
    private bool _seCerro;

    public event EventHandler? Decidida;

    public event EventHandler? BasePorCorregir;

    public Aviso Aviso { get; } = new();

    [ObservableProperty]
    public partial string Base { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string EfectivoPrevio { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool Abriendo { get; private set; }

    public AntesDeCobrar Decision { get; private set; } = AntesDeCobrar.Cancelar;

    public async Task<AntesDeCobrar> PreguntarAsync(Func<Task<bool>> sePuedeVender, Action mostrar)
    {
        ArgumentNullException.ThrowIfNull(sePuedeVender);
        ArgumentNullException.ThrowIfNull(mostrar);
        if (!await HayQuePreguntarAsync())
        {
            return AntesDeCobrar.Cobrar;
        }

        return await sePuedeVender() ? await MostrarAsync(mostrar) : AntesDeCobrar.Cancelar;
    }

    public void AlCerrar() => _seCerro = true;

    partial void OnBaseChanged(string value) => Aviso.Ocultar();

    // Con ejecuciones a la vez, el botón no pierde el foco del teclado.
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

        if (await AbrirAsync(baseInicial))
        {
            Cobrar();
        }
    }

    private async Task<bool> AbrirAsync(decimal baseInicial)
    {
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

        return abierta;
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
