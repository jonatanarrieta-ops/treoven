using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Application.Configuracion;
using Ledger.Application.Seguridad;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Configuracion;

public sealed partial class ConfiguracionViewModel(
    IServicioDeConfiguracion configuracion,
    IServicioDeAcceso acceso,
    ListasViewModel listas,
    MarcaDelNegocio marca,
    IDialogos dialogos) : ObservableObject
{
    public ListasViewModel Listas => listas;

    public MarcaDelNegocio Marca => marca;

    public Aviso AvisoNegocio { get; } = new();

    public Aviso AvisoSeguridad { get; } = new();

    public string Version { get; } =
        $"Ledger versión {Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "desconocida"}";

    // ----- Datos del negocio -----

    [ObservableProperty]
    public partial string NombreNegocio { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Documento { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Telefono { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Direccion { get; set; } = string.Empty;

    // ----- Seguridad -----

    [ObservableProperty]
    public partial string ContrasenaActual { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ContrasenaNueva { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Confirmacion { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayCodigoNuevo))]
    public partial string CodigoNuevo { get; set; } = string.Empty;

    public bool HayCodigoNuevo => CodigoNuevo.Length > 0;

    public async Task CargarAsync()
    {
        var datos = await configuracion.ObtenerAsync();
        NombreNegocio = datos.NombreNegocio;
        Documento = datos.Recibo.Documento ?? string.Empty;
        Telefono = datos.Recibo.Telefono ?? string.Empty;
        Direccion = datos.Recibo.Direccion ?? string.Empty;
        AvisoNegocio.Ocultar();
        await listas.CargarAsync();
    }

    [RelayCommand]
    private async Task CambiarLogoAsync()
    {
        string? archivo = dialogos.ElegirImagen();
        if (archivo is not null)
        {
            MostrarResultadoDelLogo(await marca.CambiarLogoAsync(archivo), "Logo cambiado. Ya se ve en el menú y en la entrada.");
        }
    }

    [RelayCommand]
    private async Task QuitarLogoAsync() =>
        MostrarResultadoDelLogo(await marca.CambiarLogoAsync(null), "Se quitó el logo. Ahora se ven las iniciales.");

    private void MostrarResultadoDelLogo(Domain.Common.Resultado resultado, string exito)
    {
        if (resultado.EsExitoso)
        {
            AvisoNegocio.MostrarExito(exito);
        }
        else
        {
            AvisoNegocio.MostrarError(resultado.Error!);
        }
    }

    [RelayCommand]
    private async Task GuardarNegocioAsync()
    {
        // Esta pantalla aún no edita el mensaje ni el formato del recibo: se conservan los guardados.
        var recibo = (await configuracion.ObtenerAsync()).Recibo;
        var datos = new DatosNegocio(
            NombreNegocio, recibo with { Documento = Documento, Telefono = Telefono, Direccion = Direccion });
        var resultado = await configuracion.GuardarAsync(datos);
        if (!resultado.EsExitoso)
        {
            AvisoNegocio.MostrarError(resultado.Error!);
            return;
        }

        await CargarAsync();
        await marca.CargarAsync();
        AvisoNegocio.MostrarExito("Datos del negocio guardados.");
    }

    [RelayCommand]
    private async Task CambiarContrasenaAsync()
    {
        var resultado = await acceso.CambiarContrasenaAsync(ContrasenaActual, ContrasenaNueva, Confirmacion);
        if (!resultado.EsExitoso)
        {
            AvisoSeguridad.MostrarError(resultado.Error!);
            return;
        }

        LimpiarContrasenas();
        AvisoSeguridad.MostrarExito("Contraseña cambiada. Úsela la próxima vez que abra el sistema.");
    }

    [RelayCommand]
    private async Task GenerarCodigoAsync()
    {
        var resultado = await acceso.GenerarNuevoCodigoAsync(ContrasenaActual);
        if (!resultado.EsExitoso)
        {
            AvisoSeguridad.MostrarError(resultado.Error!);
            return;
        }

        LimpiarContrasenas();
        CodigoNuevo = resultado.Valor;
        AvisoSeguridad.MostrarAdvertencia("Anote el código nuevo. El anterior ya no sirve.");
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
