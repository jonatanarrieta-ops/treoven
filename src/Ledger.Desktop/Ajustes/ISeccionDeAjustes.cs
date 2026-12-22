namespace Ledger.Desktop.Ajustes;

// Una pestaña de Ajustes: lee lo guardado cada vez que se abre.
public interface ISeccionDeAjustes
{
    Task CargarAsync();
}
