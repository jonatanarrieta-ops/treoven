using CommunityToolkit.Mvvm.ComponentModel;
using Ledger.Application.Productos;

namespace Ledger.Desktop.Productos;

public enum TipoDeAviso
{
    Todos,
    PorReponer,
    SinVender,
    GananciaBaja,
}

// Cuántos productos necesitan atención por un motivo. Tocarlo deja solo esos en la lista.
public sealed partial class AvisoDeBodega(TipoDeAviso tipo) : ObservableObject
{
    public TipoDeAviso Tipo => tipo;

    [ObservableProperty]
    public partial int Cantidad { get; private set; }

    public void Contar(IEnumerable<ProductoEnBodega> productos) => Cantidad = productos.Count(Incluye);

    // Solo los activos: así la cantidad es la de las filas que se ven al tocarlo.
    public bool Incluye(ProductoEnBodega producto)
    {
        ArgumentNullException.ThrowIfNull(producto);
        return producto.Producto.Activo && tipo switch
        {
            TipoDeAviso.PorReponer => producto.Producto.PorReponer,
            TipoDeAviso.SinVender => producto.Quieto,
            TipoDeAviso.GananciaBaja => producto.GananciaBaja,
            _ => true,
        };
    }
}
