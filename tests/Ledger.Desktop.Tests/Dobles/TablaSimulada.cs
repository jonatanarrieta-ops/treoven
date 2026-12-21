using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace Ledger.Desktop.Tests.Dobles;

// Imita lo que hace la tabla de la pantalla: cuando la lista se vacía para recargarla, suelta la fila elegida.
internal static class TablaSimulada
{
    public static void Conectar<T>(ObservableCollection<T> filas, Action soltarSeleccion) =>
        filas.CollectionChanged += (_, e) =>
        {
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                soltarSeleccion();
            }
        };
}
