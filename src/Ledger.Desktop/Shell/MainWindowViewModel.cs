using CommunityToolkit.Mvvm.ComponentModel;

namespace Ledger.Desktop.Shell;

public sealed class MainWindowViewModel : ObservableObject
{
    public string Titulo { get; } = "Ledger";
}
