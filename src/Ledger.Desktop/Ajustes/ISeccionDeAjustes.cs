namespace Ledger.Desktop.Ajustes;

// Una pestaña de Ajustes: lee lo guardado la primera vez que se abre.
public interface ISeccionDeAjustes
{
    Task CargarAsync();
}
