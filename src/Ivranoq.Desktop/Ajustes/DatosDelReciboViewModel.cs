using CommunityToolkit.Mvvm.ComponentModel;
using Ivranoq.Domain.Configuracion;

namespace Ivranoq.Desktop.Ajustes;

public sealed partial class DatosDelReciboViewModel : ObservableObject
{
    [ObservableProperty]
    public partial string Documento { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Telefono { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Direccion { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Mensaje { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EsTirilla), nameof(EsMediaCarta))]
    private partial FormatoDeRecibo Formato { get; set; } = FormatoDeRecibo.Tirilla;

    public bool EsTirilla
    {
        get => Formato == FormatoDeRecibo.Tirilla;
        set => CambiarSi(value, FormatoDeRecibo.Tirilla);
    }

    public bool EsMediaCarta
    {
        get => Formato == FormatoDeRecibo.MediaCarta;
        set => CambiarSi(value, FormatoDeRecibo.MediaCarta);
    }

    public void Mostrar(DatosDelRecibo datos)
    {
        ArgumentNullException.ThrowIfNull(datos);

        Documento = datos.Documento ?? string.Empty;
        Telefono = datos.Telefono ?? string.Empty;
        Direccion = datos.Direccion ?? string.Empty;
        Mensaje = datos.Mensaje ?? string.Empty;
        Formato = datos.Formato;
    }

    public DatosDelRecibo Leer() => new(Documento, Telefono, Direccion, Mensaje, Formato);

    private void CambiarSi(bool elegido, FormatoDeRecibo formato)
    {
        if (elegido)
        {
            Formato = formato;
        }
    }
}
