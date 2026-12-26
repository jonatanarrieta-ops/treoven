namespace Treoven.Desktop.Shell;

public interface INavegador
{
    void IrA(Type pagina);
}

public sealed class Navegador(MainWindowViewModel menu) : INavegador
{
    public void IrA(Type pagina) => menu.IrA(pagina);
}
