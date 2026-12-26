using System.Globalization;
using Treoven.Application.Productos;
using Treoven.Desktop.Common;

namespace Treoven.Desktop.Productos;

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
            titulo,
            activos.Count == 1 ? " · 1 producto" : $" · {activos.Count} productos",
            $"{CantidadEnTexto.EnUnidades(unidades)} · ",
            FormatoMoneda.Formatear(valor));
    }

    // Lo de los inactivos sale de restar, para que los centavos no lo descuadren con Balance, que los cuenta a todos.
    public static string Resumir(IReadOnlyCollection<ProductoEnBodega> productos)
    {
        var (unidades, valor) = Sumar(productos.Where(p => p.Producto.Activo));
        var (todas, valorDeTodas) = Sumar(productos);
        string resumen = $"Inventario a precio real {FormatoMoneda.Formatear(valor)} · {CantidadEnTexto.EnUnidades(unidades)}";
        return todas == unidades
            ? resumen
            : $"{resumen} · más {CantidadEnTexto.EnUnidades(todas - unidades)} de inactivos por "
                + FormatoMoneda.SinPartir(FormatoMoneda.Formatear(valorDeTodas - valor));
    }

    private static (int Unidades, decimal Valor) Sumar(IEnumerable<ProductoEnBodega> productos)
    {
        var lista = productos.Select(p => p.Producto).ToList();
        return (lista.Sum(p => p.StockActual), FormatoMoneda.EnPesos(lista.Sum(p => p.StockActual * p.Costo)));
    }
}

public sealed record FilaDeBodega(ProductoEnBodega Bodega, GrupoDeBodega Grupo, string? RutaMiniatura, DateOnly Hoy, bool VerVendidas)
{
    // La barra se llena con el triple del mínimo para ver a tiempo lo que se va acercando.
    private const int MinimosParaLlenar = 3;

    public ProductoResumen Producto => Bodega.Producto;

    public string Unidades => $"{Producto.StockActual:N0}";

    public string? Vendidas => VerVendidas ? $"{(Producto.Codigo is null ? null : " · ")}{EnVendidas}" : null;

    // Sin precio de venta no hay porcentaje, pero lo que costó algo tiene que avisar.
    public string? Ganancia => Bodega.Ganancia is int ganancia
        ? FormatoPorcentaje.Formatear(ganancia)
        : SinPrecioDeVenta ? "—" : null;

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

    public string Lectura
    {
        get
        {
            string?[] partes =
            [
                Producto.Nombre,
                Producto.Activo ? null : "inactivo",
                Producto.Codigo is null ? null : $"código {Producto.Codigo}",
                VerVendidas ? EnVendidas : null,
                Producto.PorReponer ? $"{CantidadEnTexto.EnUnidades(Producto.StockActual)}, por reponer" : CantidadEnTexto.EnUnidades(Producto.StockActual),
                FormatoMoneda.Formatear(Producto.PrecioVenta),
                SinPrecioDeVenta ? "sin precio de venta" : Ganancia is null ? null : $"ganancia {Ganancia}",
                $"última venta: {UltimaVenta.ToLower(CultureInfo.CurrentCulture)}",
            ];
            return string.Join(", ", partes.Where(p => p is not null));
        }
    }

    private string EnVendidas => Bodega.VendidasEnElPeriodo == 1 ? "1 vendida" : $"{Bodega.VendidasEnElPeriodo:N0} vendidas";

    private bool SinPrecioDeVenta => Bodega is { Ganancia: null, GananciaBaja: true };
}
