using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Seguridad;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ajustes;

public sealed partial class SeguridadViewModel(IServicioDeAcceso acceso) : ObservableObject, ISeccionDeAjustes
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

    public bool HayCodigoNuevo => CodigoNuevo.Length > 0;

    // Al volver a la sección no queda a la vista nada de lo que se escribió ni el código que se generó antes.
    public Task CargarAsync()
    {
        LimpiarContrasenas();
        OcultarCodigo();
        Aviso.Ocultar();
        return Task.CompletedTask;
    }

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
        Aviso.MostrarExito("Contraseña cambiada. Úsela la próxima vez que abra el sistema.");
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
        CodigoNuevo = resultado.Valor;
        Aviso.MostrarAdvertencia("Anote el código nuevo. El anterior ya no sirve.");
    }

    [RelayCommand]
    private void OcultarCodigo() => CodigoNuevo = string.Empty;

    private void LimpiarContrasenas()
    {
        ContrasenaActual = string.Empty;
        ContrasenaNueva = string.Empty;
        Confirmacion = string.Empty;
    }
}
