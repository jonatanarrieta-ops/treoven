using System.Globalization;
using Ledger.Application.Compras;
using Ledger.Desktop.Common;

namespace Ledger.Desktop.Compras;

// El total es nulo cuando ese mes solo tiene compras anuladas.
public sealed record MesDeCompras(string Titulo, string? Total);

public sealed record FilaDeCompra(CompraResumen Compra, MesDeCompras Mes, DateOnly Hoy, IReadOnlyList<FotoDeMuestra> Fotos)
{
    public string DiaDeLaSemana => FechasEnTexto.DiaDeLaSemana(Compra.Fecha);

    public string Estado => Compra.Anulada ? "Anulada" : CantidadEnTexto.EnUnidades(Compra.Unidades);

    public string Lectura =>
        $"{Compra.Proveedor}, {EnMedio(FechasEnTexto.DiaCompleto(Compra.Fecha, Hoy))}, {Compra.Productos}, {EnMedio(Estado)}, "
        + FormatoMoneda.Formatear(Compra.Total);

    private static string EnMedio(string texto) => texto.ToLower(CultureInfo.CurrentCulture);
}
