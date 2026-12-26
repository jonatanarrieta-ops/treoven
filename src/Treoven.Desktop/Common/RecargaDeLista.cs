namespace Treoven.Desktop.Common;

// Al recargar, la tabla suelta la fila elegida. Reaccionar a eso borraría el aviso o lo que se está escribiendo.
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
