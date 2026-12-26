namespace Treoven.Desktop.Arranque;

// Con OnExplicitShutdown, un error al arrancar dejaría el programa abierto sin ninguna ventana.
public static class ArranqueVigilado
{
    public static async Task EjecutarAsync(Func<Task> iniciar, Action<Exception> avisar, Action cerrar)
    {
        ArgumentNullException.ThrowIfNull(iniciar);
        ArgumentNullException.ThrowIfNull(avisar);
        ArgumentNullException.ThrowIfNull(cerrar);

        try
        {
            await iniciar();
        }
        catch (Exception ex)
        {
            try
            {
                avisar(ex);
            }
            finally
            {
                // Sin memoria, el aviso también puede fallar.
                cerrar();
            }
        }
    }
}
