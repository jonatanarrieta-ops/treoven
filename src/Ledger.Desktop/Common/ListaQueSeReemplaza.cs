using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Ledger.Desktop.Common;

// Avisa una sola vez. Con miles de filas, una vista agrupada que recibe un aviso por cada una deja quieta la ventana.
public sealed class ListaQueSeReemplaza<T> : ObservableCollection<T>
{
    public void Reemplazar(IReadOnlyList<T> origen)
    {
        ArgumentNullException.ThrowIfNull(origen);
        CheckReentrancy();
        Items.Clear();
        foreach (var elemento in origen)
        {
            Items.Add(elemento);
        }

        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
