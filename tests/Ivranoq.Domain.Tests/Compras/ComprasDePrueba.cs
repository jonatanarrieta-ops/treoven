using Ivranoq.Domain.Common;
using Ivranoq.Domain.Compras;
using Ivranoq.Domain.Productos;

namespace Ivranoq.Domain.Tests.Compras;

internal static class ComprasDePrueba
{
    internal static readonly DateTime Ahora = new(2026, 12, 3, 10, 0, 0);
    internal static readonly DateOnly Hoy = DateOnly.FromDateTime(Ahora);
    internal static readonly Proveedor Temu = Proveedor.Crear("Temu", null).Valor;

    internal static Producto Producto(int numero, decimal costo, int stock = 0)
    {
        var producto = Domain.Productos.Producto.Crear(
            new DatosDeProducto(null, $"Producto {numero}", null, Money.De(costo), Money.De(costo * 2), null), Ahora).Valor;
        if (stock > 0)
        {
            producto.RegistrarStockInicial(stock, Ahora);
        }

        return producto;
    }

    internal static Compra Registrar(decimal cargos, params LineaDeCompra[] lineas) =>
        Compra.Registrar(Temu, Hoy, null, Money.De(cargos), lineas, Ahora).Valor.Compra;
}
