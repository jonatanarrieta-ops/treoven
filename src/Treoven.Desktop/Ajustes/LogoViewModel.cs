using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Treoven.Desktop.Common;
using Treoven.Domain.Common;

namespace Treoven.Desktop.Ajustes;

public sealed partial class LogoViewModel(MarcaDelNegocio marca, IDialogos dialogos) : ObservableObject
{
    public MarcaDelNegocio Marca => marca;

    public Aviso Aviso { get; } = new();

    [RelayCommand]
    private async Task CambiarAsync()
    {
        string? archivo = dialogos.ElegirImagen();
        if (archivo is not null)
        {
            MostrarResultado(
                await marca.CambiarLogoAsync(archivo), "Logo cambiado. Ya se ve en el menú y en la entrada.");
        }
    }

    [RelayCommand]
    private async Task QuitarAsync() =>
        MostrarResultado(await marca.CambiarLogoAsync(null), "Se quitó el logo. Ahora se ven las iniciales.");

    private void MostrarResultado(Resultado resultado, string exito)
    {
        if (resultado.EsExitoso)
        {
            Aviso.MostrarExito(exito);
        }
        else
        {
            Aviso.MostrarError(resultado.Error!);
        }
    }
}
