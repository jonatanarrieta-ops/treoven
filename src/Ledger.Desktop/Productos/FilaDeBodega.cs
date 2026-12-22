using System.Globalization;
using Ledger.Application.Productos;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Productos;

// Unidades y valor, a precio real y sin contar los inactivos; nulos si el grupo solo tiene de esos.
public sealed record GrupoDeBodega(string Titulo, string Cantidad, string? Unidades, string? Valor)
{
    public static GrupoDeBodega De(string titulo, IEnumerable<ProductoEnBodega> productos)
    {
        var activos = productos.Where(p => p.Producto.Activo).ToList();
        if (activos.Count == 0)
        {
            return new GrupoDeBodega(titulo, " · solo inactivos", null, null);
        }

        var (unidades, valor) = Sumar(activos);
        return new GrupoDeBodega(
            titulo, activos.Count == 1 ? " · 1 producto" : $" · {activos.Count} productos", $"{EnUnidades(unidades)} · ", valor);
    }

    // "Inventario a precio real $ 14.250.000 · 412 unidades".
    public static string Resumir(IEnumerable<ProductoEnBodega> productos)
    {
        var (unidades, valor) = Sumar(productos.Where(p => p.Producto.Activo));
        return $"Inventario a precio real {valor} · {EnUnidades(unidades)}";
    }

    public static string EnUnidades(int cantidad) =>
        cantidad == 1 ? "1 unidad" : $"{cantidad:N0} unidades";

    private static (int Unidades, string Valor) Sumar(IEnumerable<ProductoEnBodega> productos)
    {
        var lista = productos.Select(p => p.Producto).ToList();
        return (lista.Sum(p => p.StockActual), FormatoMoneda.Formatear(lista.Sum(p => p.StockActual * p.Costo)));
    }
}

public sealed record FilaDeBodega(ProductoEnBodega Bodega, GrupoDeBodega Grupo, string? RutaMiniatura, DateOnly Hoy)
{
    // Con el triple del mínimo la barra se ve llena: así deja ver a tiempo lo que se va acercando.
    private const int MinimosParaLlenar = 3;

    public ProductoResumen Producto => Bodega.Producto;

    public string Unidades => $"{Producto.StockActual:N0}";

    public string? Ganancia => Bodega.Ganancia is int ganancia ? FormatoPorcentaje.Formatear(ganancia) : null;

    // De 0 a 100. Nulo si no hay un mínimo con qué comparar.
    public double? Existencias => Producto switch
    {
        { StockActual: <= 0 } => 0,
        { StockMinimo: > 0 and int minimo } => Math.Min(100d, 100d * Producto.StockActual / (minimo * MinimosParaLlenar)),
        _ => null,
    };

    public string UltimaVenta => Bodega.UltimaVenta is DateTime fecha
        ? (Hoy.DayNumber - DateOnly.FromDateTime(fecha).DayNumber) switch
        {
            <= 0 => "Vendido hoy",
            1 => "Ayer",
            int dias => $"Hace {dias} días",
        }
        : "Sin ventas";

    // Lo que dice un lector de pantalla al recorrer la lista.
    public string Lectura
    {
        get
        {
            string?[] partes =
            [
                Producto.Nombre,
                Producto.Activo ? null : "inactivo",
                Producto.Codigo is null ? null : $"código {Producto.Codigo}",
                Producto.PorReponer ? $"{GrupoDeBodega.EnUnidades(Producto.StockActual)}, por reponer" : GrupoDeBodega.EnUnidades(Producto.StockActual),
                FormatoMoneda.Formatear(Producto.PrecioVenta),
                Ganancia is null ? null : $"ganancia {Ganancia}",
                $"última venta: {UltimaVenta.ToLower(CultureInfo.CurrentCulture)}",
            ];
            return string.Join(", ", partes.Where(p => p is not null));
        }
    }
}
