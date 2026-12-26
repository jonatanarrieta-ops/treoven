using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Treoven.Application.Seguridad;
using Treoven.Desktop.Common;
using Treoven.Desktop.Seguridad;

namespace Treoven.Desktop.Ajustes;

public sealed partial class SeguridadViewModel(IServicioDeAcceso acceso) : ObservableObject, ISeccionDeAjustes, IAvisaAlSalir
{
    private const string GenerandoElCodigo =
        "Se está generando el código nuevo. Si sale ahora, puede que no alcance a verlo y que el que tenía anotado ya no sirva.";

    public Aviso Aviso { get; } = new();

    [ObservableProperty]
    public partial string ContrasenaActual { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ContrasenaNueva { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Confirmacion { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayCodigoNuevo))]
    public partial string CodigoNuevo { get; private set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OcultarCodigoCommand))]
    public partial bool CodigoAnotado { get; set; }

    // Corre una sola acción a la vez: las dos guardan el acceso entero, y la última desharía lo de la otra.
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CambiarContrasenaCommand), nameof(GenerarCodigoCommand))]
    private partial bool Ocupado { get; set; }

    private bool Libre => !Ocupado;

    public bool HayCodigoNuevo => CodigoNuevo.Length > 0;

    public string? AdvertenciaAlSalir =>
        GenerarCodigoCommand.IsRunning ? GenerandoElCodigo
        : HayCodigoNuevo && !CodigoAnotado ? CodigoDeRecuperacion.AdvertenciaSinAnotar
        : null;

    public Task CargarAsync() => Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(Libre))]
    private async Task CambiarContrasenaAsync()
    {
        var resultado = await TrabajarAsync(() => acceso.CambiarContrasenaAsync(ContrasenaActual, ContrasenaNueva, Confirmacion));
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        LimpiarContrasenas();
        Aviso.MostrarExito("Contraseña cambiada. Úsela la próxima vez que abra el programa.");
    }

    [RelayCommand(CanExecute = nameof(Libre))]
    private async Task GenerarCodigoAsync()
    {
        var resultado = await TrabajarAsync(() => acceso.GenerarNuevoCodigoAsync(ContrasenaActual));
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        LimpiarContrasenas();
        CodigoAnotado = false;
        CodigoNuevo = resultado.Valor;
        Aviso.MostrarAdvertencia("Anote el código nuevo. El anterior ya no sirve.");
    }

    [RelayCommand(CanExecute = nameof(CodigoAnotado))]
    private void OcultarCodigo() => CodigoNuevo = string.Empty;

    private async Task<T> TrabajarAsync<T>(Func<Task<T>> accion)
    {
        Ocupado = true;
        try
        {
            return await accion();
        }
        finally
        {
            Ocupado = false;
        }
    }

    private void LimpiarContrasenas()
    {
        ContrasenaActual = string.Empty;
        ContrasenaNueva = string.Empty;
        Confirmacion = string.Empty;
    }
}
