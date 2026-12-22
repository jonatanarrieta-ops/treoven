namespace Ledger.Desktop.Shell;

// Permite que un ViewModel pida ir a otra página del menú sin conocer la ventana principal.
public interface INavegador
{
    void IrA(Type pagina);
}

public sealed class Navegador(MainWindowViewModel menu) : INavegador
{
    public void IrA(Type pagina) => menu.IrA(pagina);
}
