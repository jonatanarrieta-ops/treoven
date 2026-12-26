using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Treoven.Desktop.Tests.Dobles;

// La tabla de WPF suelta la fila elegida cuando la lista se vacía para recargarla.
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

    public static void Conectar(INotifyPropertyChanged dueno, string lista, Action soltarSeleccion) =>
        dueno.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == lista)
            {
                soltarSeleccion();
            }
        };
}
