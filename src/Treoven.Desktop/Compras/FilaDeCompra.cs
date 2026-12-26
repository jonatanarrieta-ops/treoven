using Treoven.Application.Common;
using Treoven.Application.Compras;
using Treoven.Desktop.Common;

namespace Treoven.Desktop.Compras;

// El total es nulo cuando ese mes solo tiene compras anuladas.
public sealed record MesDeCompras(string Titulo, string? Total);

public sealed record FilaDeCompra(CompraResumen Compra, MesDeCompras Mes, DateOnly Hoy, IReadOnlyList<FotoDeMuestra> Fotos)
{
    public string DiaDeLaSemana => FechasEnTexto.DiaDeLaSemana(Compra.Fecha);

    public string Estado => Compra.Anulada ? "Anulada" : CantidadEnTexto.EnUnidades(Compra.Unidades);

    public string Lectura =>
        $"{Compra.Proveedor}, {PrimeraLetra.EnMinuscula(FechasEnTexto.DiaCompleto(Compra.Fecha, Hoy))}, {Compra.Productos}, "
        + $"{PrimeraLetra.EnMinuscula(Estado)}, {FormatoMoneda.Formatear(Compra.Total)}";
}
