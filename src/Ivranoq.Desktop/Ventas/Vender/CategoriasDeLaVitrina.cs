using System.Collections.ObjectModel;
using Ivranoq.Application.Productos;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Ventas.Vender;

public sealed class CategoriasDeLaVitrina(Action alElegir)
{
    private OpcionDeFiltro<Guid?>? _elegida;

    public ObservableCollection<OpcionDeFiltro<Guid?>> Opciones { get; } = [];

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
