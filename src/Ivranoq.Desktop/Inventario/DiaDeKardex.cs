using System.Globalization;
using Ivranoq.Application.Inventario;
using Ivranoq.Desktop.Common;
using Ivranoq.Domain.Inventario;

namespace Ivranoq.Desktop.Inventario;

public sealed record DiaDeKardex(DateOnly Dia, string Titulo)
{
    public static DiaDeKardex De(DateTime fecha, DateOnly hoy)
    {
        var dia = DateOnly.FromDateTime(fecha);
        return new DiaDeKardex(dia, FechasEnTexto.Dia(dia, hoy));
    }
}

public sealed record FilaDeKardex(MovimientoDeKardex Movimiento, DiaDeKardex Dia, bool EsElUltimo)
{
    public SentidoDeMovimiento Sentido => Sentidos.De(Movimiento);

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

    public string Lectura
    {
        get
        {
            string?[] partes = [Titulo, Movio, Detalle, $"{Rotulo.ToLower(CultureInfo.CurrentCulture)} {Unidades}"];
            return string.Join(", ", partes.Where(p => p is not null));
        }
    }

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
