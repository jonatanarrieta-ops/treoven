using Ledger.Domain.Common;
using Ledger.Domain.Compras;

namespace Ledger.Domain.Gastos;

public enum TipoGasto
{
    Fijo = 1,
    Variable = 2,
}

public sealed record DatosDeGasto(
    TipoGasto Tipo, string? Concepto, DateOnly Fecha, Money Valor, Proveedor? Proveedor, string? Nota);

// Fijos (arriendo, luz...) y otros (bolsas, stickers...) en una sola tabla. Las compras de mercancía no son gastos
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

    public Money Valor { get; private set; }

    public int? ProveedorId { get; private set; }

    public Proveedor? Proveedor { get; private set; }

    public string? Nota { get; private set; }

    public static Resultado<Gasto> Crear(DatosDeGasto datos)
    {
        var gasto = new Gasto();
        var resultado = gasto.Actualizar(datos);
        return resultado.EsExitoso ? Resultado.Exito(gasto) : Resultado.Fallo<Gasto>(resultado.Error!);
    }

    public Resultado Actualizar(DatosDeGasto datos)
    {
        ArgumentNullException.ThrowIfNull(datos);

        if (!Enum.IsDefined(datos.Tipo))
        {
            return Resultado.Fallo("Elija si el gasto es fijo o variable.");
        }

        if (string.IsNullOrWhiteSpace(datos.Concepto))
        {
            return Resultado.Fallo("Escriba el concepto del gasto, por ejemplo Arriendo o Bolsas.");
        }

        if (datos.Concepto.Trim().Length > LongitudMaximaConcepto)
        {
            return Resultado.Fallo($"El concepto no puede tener más de {LongitudMaximaConcepto} caracteres.");
        }

        // El sistema viejo aceptaba valores negativos.
        if (datos.Valor <= Money.Cero)
        {
            return Resultado.Fallo("El valor del gasto debe ser mayor que cero.");
        }

        if (datos.Nota?.Trim().Length > LongitudMaximaNota)
        {
            return Resultado.Fallo($"La nota no puede tener más de {LongitudMaximaNota} caracteres.");
        }

        Tipo = datos.Tipo;
        Concepto = datos.Concepto.Trim();
        Fecha = datos.Fecha;
        Valor = datos.Valor;
        Proveedor = datos.Proveedor;
        ProveedorId = datos.Proveedor?.Id is > 0 ? datos.Proveedor.Id : null;
        Nota = string.IsNullOrWhiteSpace(datos.Nota) ? null : datos.Nota.Trim();
        return Resultado.Exito();
    }

    // RF-GAS-04: el mismo gasto fijo en otro mes, el mismo día (o el último día si ese mes es más corto).
    public Gasto CopiarAlMes(int anio, int mes)
    {
        int dia = Math.Min(Fecha.Day, DateTime.DaysInMonth(anio, mes));
        return new Gasto
        {
            Tipo = Tipo,
            Concepto = Concepto,
            Fecha = new DateOnly(anio, mes, dia),
            Valor = Valor,
            ProveedorId = ProveedorId,
            Nota = Nota,
        };
    }
}
