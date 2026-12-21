using Ledger.Application.Ventas;
using Ledger.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

// Cartera: cada cliente con lo que compró y lo que debe, sin contar ventas anuladas.
public sealed class ConsultaDeClientes(IDbContextFactory<LedgerDbContext> fabrica) : IConsultaDeClientes
{
    public async Task<ResultadoDeClientes> BuscarAsync(FiltroClientes filtro, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);

        var clientes = contexto.Clientes.AsNoTracking();
        string texto = TextoDeBusqueda.Normalizar(filtro.Texto);
        if (texto.Length > 0)
        {
            clientes = clientes.Where(c => c.NombreBusqueda.Contains(texto));
        }

        var lista = await clientes
            .OrderBy(c => c.NombreBusqueda)
            .Select(c => new { c.Id, c.Nombre, c.Contacto })
            .ToListAsync(cancellationToken);

        var ventas = await contexto.Ventas.AsNoTracking()
            .Where(v => !v.Anulada && v.ClienteId != null)
            .Select(v => new { ClienteId = v.ClienteId!.Value, v.Fecha, v.TotalBruto, v.Saldo })
            .ToListAsync(cancellationToken);
        var porCliente = ventas.ToLookup(v => v.ClienteId);

        var resultado = lista.Select(c =>
        {
            var suyas = porCliente[c.Id].ToList();
            return new ClienteConSaldo(
                c.Id,
                c.Nombre,
                c.Contacto,
                suyas.Count,
                suyas.Sum(v => v.TotalBruto.Valor),
                suyas.Sum(v => v.Saldo.Valor),
                suyas.Count == 0 ? null : suyas.Max(v => v.Fecha));
        });
        if (filtro.SoloQueDeben)
        {
            resultado = resultado.Where(c => c.Debe > 0).OrderByDescending(c => c.Debe);
        }

        var deudas = ventas.Where(v => v.Saldo != Money.Cero).ToList();
        return new ResultadoDeClientes(
            [.. resultado],
            deudas.Sum(v => v.Saldo.Valor),
            deudas.Select(v => v.ClienteId).Distinct().Count());
    }
}
