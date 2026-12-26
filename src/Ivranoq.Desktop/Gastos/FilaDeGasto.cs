using Ivranoq.Application.Common;
using Ivranoq.Application.Gastos;
using Ivranoq.Desktop.Common;

namespace Ivranoq.Desktop.Gastos;

public sealed record FilaDeGasto(GastoResumen Gasto, DateOnly Hoy)
{
    // El proveedor va al final porque es lo que se corta si no cabe.
    public string Detalle => Unir(
        FechasEnTexto.DiaCorto(Gasto.Fecha, Hoy), Gasto.DeCaja ? "con plata de la caja" : null, Gasto.Proveedor);

    public string Lectura => Unir(
        Gasto.Concepto,
        PrimeraLetra.EnMinuscula(FechasEnTexto.DiaCompleto(Gasto.Fecha, Hoy)),
        Gasto.Proveedor,
        Gasto.DeCaja ? "pagado con plata de la caja" : null,
        FormatoMoneda.Formatear(Gasto.Valor));

    private static string Unir(params string?[] partes) => string.Join(", ", partes.Where(p => p is not null));
}

public sealed record FilaQueFalta(FijoQueFalta Fijo, DateOnly MesPasado)
{
    public string Detalle => FormatoMoneda.SinPartir(
        $"Falta este mes. En {FechasEnTexto.NombreDelMes(MesPasado)}: {FormatoMoneda.Formatear(Fijo.Valor)}");

    public string Lectura => $"Registrar {Fijo.Concepto}. {Detalle}";
}
