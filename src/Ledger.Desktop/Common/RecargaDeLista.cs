namespace Ledger.Desktop.Common;

// Al recargar una lista, la tabla suelta la fila elegida y luego se vuelve a elegir. Mientras dura, la pantalla no debe
// reaccionar a esos cambios de selección: borraría lo que se está escribiendo o el aviso que se acaba de mostrar.
public sealed class RecargaDeLista
{
    public bool EnCurso { get; private set; }

    public void Hacer(Action recargar)
    {
        ArgumentNullException.ThrowIfNull(recargar);
        EnCurso = true;
        try
        {
            recargar();
        }
        finally
        {
            EnCurso = false;
        }
    }
}
