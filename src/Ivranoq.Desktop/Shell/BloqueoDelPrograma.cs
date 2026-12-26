using CommunityToolkit.Mvvm.ComponentModel;

namespace Ivranoq.Desktop.Shell;

// Mientras se cambian todos los datos no se puede vender ni cerrar: lo que se guardara iría a una base que ya se va.
public sealed partial class BloqueoDelPrograma : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EstaActivo))]
    public partial string? Mensaje { get; private set; }

    public bool EstaActivo => Mensaje is not null;

    public void Activar(string mensaje) => Mensaje = mensaje;

    public void Quitar() => Mensaje = null;
}
