using System.Collections.ObjectModel;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Ventas.Vender;

public sealed class CategoriasDeLaVitrina(Action alElegir)
{
    private OpcionDeFiltro<Guid?>? _elegida;

    public ObservableCollection<OpcionDeFiltro<Guid?>> Opciones { get; } = [];

    // Nulo es "Todo".
    public string? Elegida => _elegida?.Valor is null ? null : _elegida.Nombre;

    public void Mostrar(IReadOnlyList<OpcionDeLista> categorias)
    {
        var anterior = _elegida?.Valor;
        OpcionDeFiltro<Guid?>[] nuevas =
        [
            new(null, "Todo", Elegir),
            .. categorias.Select(c => new OpcionDeFiltro<Guid?>(c.Id, c.Nombre, Elegir)),
        ];
        Opciones.Reemplazar(nuevas);
        (nuevas.FirstOrDefault(c => c.Valor == anterior) ?? nuevas[0]).EsElegida = true;
    }

    private void Elegir(OpcionDeFiltro<Guid?> elegida)
    {
        _elegida = elegida;
        foreach (var otra in Opciones.Where(c => c != elegida))
        {
            otra.EsElegida = false;
        }

        alElegir();
    }
}
