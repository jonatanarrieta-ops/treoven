using CommunityToolkit.Mvvm.ComponentModel;
using Wpf.Ui.Controls;

namespace Ledger.Desktop.Shell;

public sealed partial class OpcionDeMenu(string texto, SymbolRegular icono, Type pagina) : ObservableObject
{
    public string Texto { get; } = texto;

    public SymbolRegular Icono { get; } = icono;

    public Type Pagina { get; } = pagina;

    [ObservableProperty]
    public partial bool EsActual { get; set; }
}
