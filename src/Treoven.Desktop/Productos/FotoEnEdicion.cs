using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Treoven.Application.Productos;
using Treoven.Desktop.Common;
using Treoven.Domain.Common;

namespace Treoven.Desktop.Productos;

public sealed partial class FotoEnEdicion(
    IServicioDeProductos servicio, IAlmacenDeImagenes imagenes, IDialogos dialogos, Aviso aviso) : ObservableObject
{
    private string? _rutaGuardada;
    private bool _seCerro;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneImagen))]
    public partial string? Ruta { get; private set; }

    public bool TieneImagen => Ruta is not null;

    public bool Preparando { get; private set; }

    public string? Nueva { get; private set; }

    public bool SeQuito { get; private set; }

    public bool Cambio => Preparando || Ruta != _rutaGuardada;

    public void Mostrar(string? imagenId)
    {
        _rutaGuardada = imagenId is null ? null : imagenes.RutaDetalle(imagenId);
        Ruta = _rutaGuardada;
    }

    // Una foto que todavía se está preparando se descarta cuando termine.
    public void Cerrar(bool conservar)
    {
        _seCerro = true;
        if (!conservar)
        {
            DescartarNueva();
        }
    }

    [RelayCommand]
    private async Task ElegirAsync()
    {
        if (dialogos.ElegirImagen() is not { } archivo)
        {
            return;
        }

        Preparando = true;
        try
        {
            Usar(await servicio.PrepararImagenAsync(archivo));
        }
        finally
        {
            Preparando = false;
        }
    }

    [RelayCommand]
    private void Quitar()
    {
        DescartarNueva();
        SeQuito = true;
        Ruta = null;
    }

    private void Usar(Resultado<string> preparada)
    {
        if (!preparada.EsExitoso)
        {
            aviso.MostrarError(preparada.Error!);
            return;
        }

        if (_seCerro)
        {
            servicio.DescartarImagen(preparada.Valor);
            return;
        }

        DescartarNueva();
        Nueva = preparada.Valor;
        SeQuito = false;
        Ruta = imagenes.RutaDetalle(Nueva);
        aviso.Ocultar();
    }

    private void DescartarNueva()
    {
        if (Nueva is not null)
        {
            servicio.DescartarImagen(Nueva);
            Nueva = null;
        }
    }
}
