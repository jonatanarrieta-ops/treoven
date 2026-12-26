using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Treoven.Application.Configuracion;
using Treoven.Desktop.Common;

namespace Treoven.Desktop.Ajustes;

public sealed partial class NegocioViewModel(
    IServicioDeConfiguracion configuracion, MarcaDelNegocio marca, LogoViewModel logo, DatosDelReciboViewModel recibo)
    : ObservableObject, ISeccionDeAjustes
{
    public LogoViewModel Logo => logo;

    public DatosDelReciboViewModel Recibo => recibo;

    public Aviso Aviso { get; } = new();

    public string Version { get; } =
        $"Ivranoq versión {Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "desconocida"}";

    public string Derechos { get; } =
        Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? string.Empty;

    public string Licencia { get; } =
        "Código abierto, licencia MIT. Contacto: " +
        Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>().Single(d => d.Key == "Contacto").Value;

    [ObservableProperty]
    public partial string NombreNegocio { get; set; } = string.Empty;

    public async Task CargarAsync()
    {
        var datos = await configuracion.ObtenerAsync();
        NombreNegocio = datos.NombreNegocio;
        recibo.Mostrar(datos.Recibo);
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        var resultado = await configuracion.GuardarAsync(new DatosNegocio(NombreNegocio, recibo.Leer()));
        if (!resultado.EsExitoso)
        {
            Aviso.MostrarError(resultado.Error!);
            return;
        }

        await CargarAsync();
        await marca.CargarAsync();
        Aviso.MostrarExito("Datos del negocio guardados.");
    }
}
