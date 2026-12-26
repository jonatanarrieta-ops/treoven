using CommunityToolkit.Mvvm.ComponentModel;
using Wpf.Ui.Controls;

namespace Treoven.Desktop.Common;

public sealed partial class Aviso : ObservableObject
{
    [ObservableProperty]
    public partial bool EstaVisible { get; set; }

    [ObservableProperty]
    public partial string Mensaje { get; set; } = string.Empty;

    [ObservableProperty]
    public partial InfoBarSeverity Severidad { get; set; }

    public bool HayError => EstaVisible && Severidad == InfoBarSeverity.Error;

    public void MostrarError(string mensaje) => Mostrar(mensaje, InfoBarSeverity.Error);

    public void MostrarExito(string mensaje) => Mostrar(mensaje, InfoBarSeverity.Success);

    public void MostrarAdvertencia(string mensaje) => Mostrar(mensaje, InfoBarSeverity.Warning);

    public void Ocultar() => EstaVisible = false;

    private void Mostrar(string mensaje, InfoBarSeverity severidad)
    {
        Mensaje = FormatoMoneda.SinPartir(mensaje);
        Severidad = severidad;
        EstaVisible = true;
    }
}
