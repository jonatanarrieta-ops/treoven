using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Domain.Configuracion;

namespace Ledger.Desktop.Ajustes;

// Los campos del recibo, sin guardar nada: los guardan Ajustes y el asistente de primer uso, cada uno a su manera.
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

    // Al elegir un formato, el otro botón avisa que se soltó: ese aviso no cambia nada.
    private void CambiarSi(bool elegido, FormatoDeRecibo formato)
    {
        if (elegido)
        {
            Formato = formato;
        }
    }
}
