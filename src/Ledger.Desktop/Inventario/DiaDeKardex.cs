using System.Globalization;
using Ledger.Application.Inventario;
using Ledger.Desktop.Common;
using Ledger.Domain.Inventario;

namespace Ledger.Desktop.Inventario;

// Un día de la línea de tiempo: "Hoy, martes 22".
public sealed record DiaDeKardex(DateOnly Dia, string Titulo)
{
    public static DiaDeKardex De(DateTime fecha, DateOnly hoy)
    {
        var dia = DateOnly.FromDateTime(fecha);
        return new DiaDeKardex(dia, FechasEnTexto.Dia(dia, hoy));
    }
}

// EsElUltimo: el más reciente del producto, el que dice cuántas hay ahora.
public sealed record FilaDeKardex(MovimientoDeKardex Movimiento, DiaDeKardex Dia, bool EsElUltimo)
{
    public SentidoDeMovimiento Sentido => Sentidos.De(Movimiento);

    // Un cambio de precio real no mueve unidades.
    public string Signo => Movimiento.Cantidad == 0 ? "$" : Movimiento.Cantidad.ToString("+#,0;−#,0", CultureInfo.CurrentCulture);

    public string Titulo => TextoDeMovimiento.TituloConNumero(Movimiento);

    public string Detalle => Movimiento switch
    {
        { Tipo: TipoMovimiento.StockInicial } => "Al crear el producto",
        _ when CambioDeCosto is string cambio => cambio,
        { Tipo: TipoMovimiento.DevolucionAnulacionVenta } => Movimiento.Cantidad == 1 ? "Volvió a la tienda" : "Volvieron a la tienda",
        { Tipo: TipoMovimiento.ReversionAnulacionCompra } => Movimiento.Cantidad == -1 ? "Salió de la tienda" : "Salieron de la tienda",
        _ => FechasEnTexto.Hora(Movimiento.Fecha),
    };

    public string Rotulo => (EsElUltimo, Movimiento.StockResultante) switch
    {
        (true, 1) => "Queda",
        (true, _) => "Quedan",
        (false, 1) => "Quedaba",
        (false, _) => "Quedaban",
    };

    public string Unidades => $"{Movimiento.StockResultante:N0}";

    // Lo que dice un lector de pantalla al recorrer la línea de tiempo.
    public string Lectura
    {
        get
        {
            string?[] partes = [Titulo, Movio, Detalle, $"{Rotulo.ToLower(CultureInfo.CurrentCulture)} {Unidades}"];
            return string.Join(", ", partes.Where(p => p is not null));
        }
    }

    // Nulo si no cambió o si, en pesos enteros, se ve igual.
    private string? CambioDeCosto
    {
        get
        {
            string? antes = Movimiento.CostoAnterior is decimal costo ? FormatoMoneda.FormatearPromedio(costo) : null;
            string ahora = FormatoMoneda.FormatearPromedio(Movimiento.CostoResultante);
            return antes is null || antes == ahora ? null : $"El precio real pasó de {antes} a {ahora}";
        }
    }

    private string? Movio => Movimiento.Cantidad switch
    {
        0 => null,
        1 => "entra 1",
        -1 => "sale 1",
        > 0 => $"entran {Movimiento.Cantidad:N0}",
        _ => $"salen {-Movimiento.Cantidad:N0}",
    };
}
