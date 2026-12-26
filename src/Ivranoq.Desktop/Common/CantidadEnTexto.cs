namespace Ivranoq.Desktop.Common;

public static class CantidadEnTexto
{
    public static string EnUnidades(int cantidad) => cantidad == 1 ? "1 unidad" : $"{cantidad:N0} unidades";
}
