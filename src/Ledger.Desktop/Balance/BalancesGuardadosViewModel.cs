using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Balance;
using Ledger.Desktop.Common;
using Ledger.Domain.Common;

namespace Ledger.Desktop.Balance;

public sealed record FilaDeGuardado(BalanceResumen Balance)
{
    public string Periodo => TextosDeBalance.Rango(Balance.Desde, Balance.Hasta);

    public string Cuando => $"Guardado el {Balance.FechaGuardado.ToString("d", CultureInfo.CurrentCulture)}";

    public string Monto => FormatoMoneda.Formatear(Balance.UtilidadNeta);

    public string LecturaDeVer => $"Ver el balance del {Periodo}, ganancia cuando lo guardó: {Monto}";

    public string LecturaDeEliminar => $"Eliminar el balance guardado del {Periodo}";
}

// Las copias guardadas, en una lista que se abre desde su botón. Lo que se ve en la página está en BalanceViewModel.
public sealed partial class BalancesGuardadosViewModel(IServicioDeBalance servicio, IDialogos dialogos) : ObservableObject
{
    // Hay que mostrar el periodo de ese balance.
    public event EventHandler<BalanceResumen>? Elegido;

    // Con error si ya no existía; en los dos casos la lista ya está al día.
    public event EventHandler<Resultado>? Eliminado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Titulo), nameof(SinGuardados))]
    public partial IReadOnlyList<FilaDeGuardado> Filas { get; private set; } = [];

    [ObservableProperty]
    public partial bool EstaAbierta { get; set; }

    public string Titulo => $"Guardados ({Filas.Count})";

    public bool SinGuardados => Filas.Count == 0;

    public async Task CargarAsync() =>
        Filas = [.. (await servicio.ListarGuardadosAsync()).Select(b => new FilaDeGuardado(b))];

    public bool Contiene(DateOnly desde, DateOnly hasta) =>
        Filas.Any(f => f.Balance.Desde == desde && f.Balance.Hasta == hasta);

    [RelayCommand]
    private void Abrir() => EstaAbierta = true;

    [RelayCommand]
    private void Ver(FilaDeGuardado fila)
    {
        EstaAbierta = false;
        Elegido?.Invoke(this, fila.Balance);
    }

    // La lista se cierra antes de preguntar: es una ventana propia y quedaría encima de la pregunta.
    [RelayCommand]
    private async Task EliminarAsync(FilaDeGuardado fila)
    {
        EstaAbierta = false;
        if (!await dialogos.ConfirmarAsync(
            "Eliminar balance guardado",
            $"¿Eliminar la copia del balance del {fila.Periodo}? Las ventas y gastos no se tocan.",
            "Eliminar"))
        {
            return;
        }

        var resultado = await servicio.EliminarGuardadoAsync(fila.Balance.Id);
        await CargarAsync();
        Eliminado?.Invoke(this, resultado);
    }
}
