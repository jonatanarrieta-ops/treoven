using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Desktop.Respaldos;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Ajustes;

public sealed record PestanaDeAjustes(string Nombre, SymbolRegular Icono, ISeccionDeAjustes Seccion);

public sealed partial class AjustesViewModel : ObservableObject
{
    public AjustesViewModel(
        NegocioViewModel negocio,
        ColoresViewModel colores,
        ListasViewModel listas,
        SeguridadViewModel seguridad,
        RespaldosViewModel respaldos)
    {
        Pestanas =
        [
            new("Negocio", SymbolRegular.BuildingShop24, negocio),
            new("Colores", SymbolRegular.Color24, colores),
            new("Listas", SymbolRegular.TagMultiple24, listas),
            new("Seguridad", SymbolRegular.LockClosed24, seguridad),
            new("Respaldos", SymbolRegular.ShieldCheckmark24, respaldos),
        ];
        Actual = Pestanas[0];
    }

    public IReadOnlyList<PestanaDeAjustes> Pestanas { get; }

    [ObservableProperty]
    public partial PestanaDeAjustes Actual { get; private set; }

    public Task CargarAsync() => Actual.Seccion.CargarAsync();

    // Elegir la pestaña en la que ya se está no la vuelve a leer: borraría lo que se esté escribiendo en ella.
    [RelayCommand]
    public async Task ElegirAsync(PestanaDeAjustes pestana)
    {
        if (pestana != Actual)
        {
            Actual = pestana;
            await CargarAsync();
        }
    }
}
