using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Shell;

public sealed class MainWindowViewModel(MarcaDelNegocio marca) : ObservableObject
{
    public MarcaDelNegocio Marca => marca;
}
