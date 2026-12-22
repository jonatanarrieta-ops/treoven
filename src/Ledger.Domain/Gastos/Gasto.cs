using Ledger.Domain.Common;
using Ledger.Domain.Compras;

namespace Ledger.Domain.Gastos;

public enum TipoGasto
{
    Fijo = 1,
    Variable = 2,
}

public sealed record DatosDeGasto(
    TipoGasto Tipo, string? Concepto, DateOnly Fecha, Money Valor, Proveedor? Proveedor, string? Nota, bool DeCaja);

// Fijos (arriendo, luz...) y otros (bolsas, empaques...) en una sola tabla. Las compras de mercancía no son gastos
// (RF-GAS-05): van al módulo de Compras porque además suben el stock.
public sealed class Gasto : Entidad
{
    public const int LongitudMaximaConcepto = 120;
    public const int LongitudMaximaNota = 200;

    private Gasto()
    {
        Concepto = string.Empty;
    }

    public TipoGasto Tipo { get; private set; }

    public string Concepto { get; private set; }

    public DateOnly Fecha { get; private set; }

    // El momento real en que se anotó, aunque Fecha sea de otro día.
    public DateTime Registrado { get; private set; }

    public Money Valor { get; private set; }

    public Guid? ProveedorId { get; private set; }

    public Proveedor? Proveedor { get; private set; }

    public string? Nota { get; private set; }

    // Se pagó con la plata del cajón.
    public bool DeCaja { get; private set; }

    public static Resultado<Gasto> Crear(DatosDeGasto datos, DateTime ahora)
    {
        var gasto = new Gasto { Registrado = ahora };
        var resultado = gasto.Actualizar(datos);
        return resultado.EsExitoso ? Resultado.Exito(gasto) : Resultado.Fallo<Gasto>(resultado.Error!);
    }

    // Cada dato por aparte, para que la pantalla pueda señalar cuál es el que está mal.
    public static Resultado RevisarConcepto(string? concepto) =>
        string.IsNullOrWhiteSpace(concepto) ? Resultado.Fallo("Escriba el concepto del gasto, por ejemplo Arriendo o Bolsas.")
        : concepto.Trim().Length > LongitudMaximaConcepto
            ? Resultado.Fallo($"El concepto no puede tener más de {LongitudMaximaConcepto} caracteres.")
        : Resultado.Exito();

    public static Resultado RevisarValor(Money valor) =>
        valor <= Money.Cero ? Resultado.Fallo("El valor del gasto debe ser mayor que cero.")
        : valor > Money.MaximoRegistrable ? Resultado.Fallo("El valor del gasto es demasiado grande. Revíselo.")
        : Resultado.Exito();

    public Resultado Actualizar(DatosDeGasto datos)
    {
        ArgumentNullException.ThrowIfNull(datos);

        if (!Enum.IsDefined(datos.Tipo))
        {
            return Resultado.Fallo("Elija si el gasto es fijo o variable.");
        }

        if ((RevisarConcepto(datos.Concepto).Error ?? RevisarValor(datos.Valor).Error) is { } error)
        {
            return Resultado.Fallo(error);
        }

        if (datos.Nota?.Trim().Length > LongitudMaximaNota)
        {
            return Resultado.Fallo($"La nota no puede tener más de {LongitudMaximaNota} caracteres.");
        }

        Tipo = datos.Tipo;
        Concepto = datos.Concepto!.Trim();
        Fecha = datos.Fecha;
        Valor = datos.Valor;
        Proveedor = datos.Proveedor;
        ProveedorId = datos.Proveedor?.Id;
        Nota = string.IsNullOrWhiteSpace(datos.Nota) ? null : datos.Nota.Trim();
        DeCaja = datos.DeCaja;
        return Resultado.Exito();
    }

    // RF-GAS-04: el mismo día en otro mes, o el último si ese mes es más corto.
    public DateOnly FechaEnMes(int anio, int mes) =>
        new(anio, mes, Math.Min(Fecha.Day, DateTime.DaysInMonth(anio, mes)));
}
