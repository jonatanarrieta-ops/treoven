using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Ledger.Desktop.Respaldos;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Ajustes;

public sealed record PestanaDeAjustes(string Nombre, SymbolRegular Icono, ISeccionDeAjustes Seccion);

public sealed partial class AjustesViewModel : ObservableObject
{
    private readonly HashSet<ISeccionDeAjustes> _cargadas = [];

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

    // Cada sección se lee una sola vez: volver a leerla borraría lo que se escribió en ella. Si no se pudo, se
    // intenta de nuevo la próxima vez que se elija.
    public async Task CargarAsync()
    {
        var seccion = Actual.Seccion;
        if (!_cargadas.Add(seccion))
        {
            return;
        }

        try
        {
            await seccion.CargarAsync();
        }
        catch
        {
            _cargadas.Remove(seccion);
            throw;
        }
    }

    [RelayCommand]
    public Task ElegirAsync(PestanaDeAjustes pestana)
    {
        Actual = pestana;
        return CargarAsync();
    }
}
