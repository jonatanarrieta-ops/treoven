using System.Globalization;
using Ledger.Application.Compras;
using Ledger.Desktop.Common;
using Ledger.Desktop.Productos;

namespace Ledger.Desktop.Compras;

// Total nulo: ese mes solo tiene compras anuladas.
public sealed record MesDeCompras(string Titulo, string? Total);

public sealed record FilaDeCompra(CompraResumen Compra, MesDeCompras Mes, DateOnly Hoy, IReadOnlyList<FotoDeMuestra> Fotos)
{
    public string DiaDeLaSemana => FechasEnTexto.DiaDeLaSemana(Compra.Fecha);

    // Lo que va bajo el total: "32 unidades" o "Anulada".
    public string Estado => Compra.Anulada ? "Anulada" : GrupoDeBodega.EnUnidades(Compra.Unidades);

    // Lo que dice un lector de pantalla al recorrer la lista.
    public string Lectura =>
        $"{Compra.Proveedor}, {EnMedio(FechasEnTexto.DiaCompleto(Compra.Fecha, Hoy))}, {Compra.Productos}, {EnMedio(Estado)}, "
        + FormatoMoneda.Formatear(Compra.Total);

    private static string EnMedio(string texto) => texto.ToLower(CultureInfo.CurrentCulture);
}
