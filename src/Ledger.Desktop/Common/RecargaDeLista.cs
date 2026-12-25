namespace Ledger.Desktop.Common;

// Al recargar, la tabla suelta la fila elegida: reaccionar a eso borraría lo que se está escribiendo o el aviso.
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
