using System.Collections.ObjectModel;

namespace Ivranoq.Desktop.Common;

public static class Colecciones
{
    public static void Reemplazar<T>(this ObservableCollection<T> destino, IEnumerable<T> origen)
    {
        ArgumentNullException.ThrowIfNull(destino);
        ArgumentNullException.ThrowIfNull(origen);
        destino.Clear();
        foreach (var elemento in origen)
        {
            destino.Add(elemento);
        }
    }
}
