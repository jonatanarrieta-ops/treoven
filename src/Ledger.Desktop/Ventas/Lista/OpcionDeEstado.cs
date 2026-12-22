using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Application.Ventas;

namespace Ledger.Desktop.Ventas.Lista;

// Un filtro de la lista; estado nulo es "Todas".
public sealed partial class OpcionDeEstado(EstadoVenta? estado, string nombre, Action<OpcionDeEstado> alElegir) : ObservableObject
{
    public EstadoVenta? Estado => estado;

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
