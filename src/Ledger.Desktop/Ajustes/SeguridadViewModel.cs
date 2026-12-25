using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Seguridad;
using Ledger.Desktop.Common;
using Ledger.Desktop.Seguridad;

namespace Ledger.Desktop.Ajustes;

public sealed partial class SeguridadViewModel(IServicioDeAcceso acceso) : ObservableObject, ISeccionDeAjustes, IAvisaAlSalir
{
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

    public bool HayCodigoNuevo => CodigoNuevo.Length > 0;

    public string? AdvertenciaAlSalir =>
        HayCodigoNuevo && !CodigoAnotado ? CodigoDeRecuperacion.AdvertenciaSinAnotar : null;

    public Task CargarAsync() => Task.CompletedTask;

    [RelayCommand]
    private async Task CambiarContrasenaAsync()
    {
        var resultado = await acceso.CambiarContrasenaAsync(ContrasenaActual, ContrasenaNueva, Confirmacion);
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        LimpiarContrasenas();
        Aviso.MostrarExito("Contraseña cambiada. Úsela la próxima vez que abra el programa.");
    }

    [RelayCommand]
    private async Task GenerarCodigoAsync()
    {
        var resultado = await acceso.GenerarNuevoCodigoAsync(ContrasenaActual);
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

    private void LimpiarContrasenas()
    {
        ContrasenaActual = string.Empty;
        ContrasenaNueva = string.Empty;
        Confirmacion = string.Empty;
    }
}
