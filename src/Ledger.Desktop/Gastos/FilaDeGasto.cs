using System.Globalization;
using Ledger.Application.Gastos;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Gastos;

public sealed record FilaDeGasto(GastoResumen Gasto, DateOnly Hoy)
{
    // "1 dic., Inmobiliaria Centro".
    public string Detalle =>
        Gasto.Proveedor is null ? FechasEnTexto.DiaCorto(Gasto.Fecha, Hoy) : $"{FechasEnTexto.DiaCorto(Gasto.Fecha, Hoy)}, {Gasto.Proveedor}";

    // Lo que dice un lector de pantalla al recorrer la lista.
    public string Lectura
    {
        get
        {
            string?[] partes =
            [
                Gasto.Concepto,
                FechasEnTexto.DiaCompleto(Gasto.Fecha, Hoy).ToLower(CultureInfo.CurrentCulture),
                Gasto.Proveedor,
                FormatoMoneda.Formatear(Gasto.Valor),
            ];
            return string.Join(", ", partes.Where(p => p is not null));
        }
    }
}

// Un gasto fijo del mes pasado que todavía no está en este. No suma en ningún total.
public sealed record FilaQueFalta(FijoQueFalta Fijo, DateOnly MesPasado)
{
    public string Detalle => FormatoMoneda.SinPartir(
        $"Falta este mes. En {FechasEnTexto.NombreDelMes(MesPasado)}: {FormatoMoneda.Formatear(Fijo.Valor)}");

    // Lo que dice un lector de pantalla en su botón.
    public string Lectura => $"Registrar {Fijo.Concepto}. {Detalle}";
}
