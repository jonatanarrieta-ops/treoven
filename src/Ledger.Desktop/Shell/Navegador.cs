using Microsoft.Extensions.DependencyInjection;

namespace Ledger.Desktop.Shell;

// Permite que un ViewModel pida ir a otra página del menú sin conocer la ventana principal.
public interface INavegador
{
    void IrA(Type pagina);
}

public sealed class Navegador(IServiceProvider servicios) : INavegador
{
    public void IrA(Type pagina) => servicios.GetRequiredService<MainWindow>().IrA(pagina);
}
