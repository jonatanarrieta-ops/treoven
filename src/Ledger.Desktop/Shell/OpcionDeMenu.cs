using CommunityToolkit.Mvvm.ComponentModel;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Shell;

// Las páginas interiores no salen en el menú: se llega a ellas desde la suya, y mientras se ven esta opción sigue marcada.
public sealed partial class OpcionDeMenu(string texto, SymbolRegular icono, Type pagina, params Type[] interiores)
    : ObservableObject
{
    public string Texto { get; } = texto;

    public SymbolRegular Icono { get; } = icono;

    public Type Pagina { get; } = pagina;

    public IReadOnlyList<Type> Interiores { get; } = interiores;

    [ObservableProperty]
    public partial bool EsActual { get; set; }
}
