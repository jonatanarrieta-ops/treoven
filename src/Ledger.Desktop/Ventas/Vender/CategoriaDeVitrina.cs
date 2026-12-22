using CommunityToolkit.Mvvm.ComponentModel;

namespace Ledger.Desktop.Ventas.Vender;

// Un filtro de la vitrina; Id nulo es "Todo".
public sealed partial class CategoriaDeVitrina(Guid? id, string nombre, Action<CategoriaDeVitrina> alElegir) : ObservableObject
{
    public Guid? Id => id;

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
