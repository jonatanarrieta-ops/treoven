using CommunityToolkit.Mvvm.ComponentModel;

namespace Treoven.Desktop.Common;

public sealed partial class OpcionDeFiltro<T>(T valor, string nombre, Action<OpcionDeFiltro<T>> alElegir) : ObservableObject
{
    public T Valor => valor;

    public string Nombre => nombre;

    [ObservableProperty]
    public partial bool EsElegida { get; set; }

    partial void OnEsElegidaChanged(bool value)
    {
        if (value)
        {
            alElegir(this);
        }
    }
}
