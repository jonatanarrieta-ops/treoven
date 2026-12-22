using Ledger.Application.Ventas;
using Ledger.Domain.Common;
using Ledger.Domain.Ventas;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Infrastructure.Persistencia.Repositorios;

// Cartera: cada cliente con lo que compró y lo que debe, sin contar ventas anuladas.
public sealed class ConsultaDeClientes(IDbContextFactory<LedgerDbContext> fabrica) : IConsultaDeClientes
{
    public async Task<ResultadoDeClientes> BuscarAsync(FiltroClientes filtro, DateOnly hoy, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        await using var contexto = await fabrica.CreateDbContextAsync(cancellationToken);

        // El resumen es de toda la cartera: se arma con todos los clientes y el filtro se aplica al final.
        var todos = await ListarAsync(contexto, hoy, cancellationToken);
        var deudas = todos.Select(c => c.Cliente.Deuda).OfType<DeudaDeCliente>().ToList();

        string texto = TextoDeBusqueda.Normalizar(filtro.Texto);
        var elegidos = todos
            .Where(c => texto.Length == 0 || c.NombreBusqueda.Contains(texto, StringComparison.Ordinal))
            .Where(c => !filtro.SoloQueDeben || c.Cliente.Deuda is not null)
            .OrderByDescending(c => c.Cliente.Deuda?.Saldo ?? 0m)
            .ThenBy(c => c.NombreBusqueda, StringComparer.Ordinal)
            .Select(c => c.Cliente);

        return new ResultadoDeClientes(
            [.. elegidos], deudas.Sum(d => d.Saldo), deudas.Count, deudas.Count(d => d.Vencida));
    }

    private static async Task<List<(string NombreBusqueda, ClienteConSaldo Cliente)>> ListarAsync(
        LedgerDbContext contexto, DateOnly hoy, CancellationToken cancellationToken)
    {
        var clientes = await contexto.Clientes.AsNoTracking()
            .Select(c => new { c.Id, c.Nombre, c.NombreBusqueda, c.Contacto, c.FechaCreacion })
            .ToListAsync(cancellationToken);
        var ventas = await contexto.Ventas.AsNoTracking()
            .Where(v => !v.Anulada && v.ClienteId != null)
            .Select(v => new VentaDeCartera(v.ClienteId!.Value, v.Fecha, v.TotalBruto, v.Saldo, v.FechaAcordada))
            .ToListAsync(cancellationToken);
        var porCliente = ventas.ToLookup(v => v.ClienteId);
        var abonos = await UltimosAbonosAsync(contexto, cancellationToken);

        return [.. clientes.Select(c =>
        {
            var suyas = porCliente[c.Id].ToList();
            DateTime? ultimoAbono = abonos.TryGetValue(c.Id, out var fecha) ? fecha : null;
            return (c.NombreBusqueda, new ClienteConSaldo(
                c.Id,
                c.Nombre,
                c.Contacto,
                c.FechaCreacion,
                suyas.Count,
                suyas.Sum(v => v.TotalBruto.Valor),
                suyas.Count == 0 ? null : suyas.Max(v => v.Fecha),
                CalcularDeuda(suyas, ultimoAbono, hoy)));
        })];
    }

    private static async Task<Dictionary<Guid, DateTime>> UltimosAbonosAsync(
        LedgerDbContext contexto, CancellationToken cancellationToken)
    {
        var abonos = await contexto.Ventas.AsNoTracking()
            .Where(v => !v.Anulada && v.ClienteId != null && v.Condicion == CondicionDePago.Credito)
            .SelectMany(v => v.Pagos.Where(p => !p.Anulado), (v, p) => new { ClienteId = v.ClienteId!.Value, p.Fecha })
            .ToListAsync(cancellationToken);
        return abonos.GroupBy(a => a.ClienteId).ToDictionary(g => g.Key, g => g.Max(a => a.Fecha));
    }

    private static DeudaDeCliente? CalcularDeuda(IEnumerable<VentaDeCartera> ventas, DateTime? ultimoAbono, DateOnly hoy)
    {
        var conSaldo = ventas.Where(v => v.Saldo != Money.Cero).ToList();
        if (conSaldo.Count == 0)
        {
            return null;
        }

        var masAntigua = conSaldo.Min(v => v.Fecha);
        return new DeudaDeCliente(
            conSaldo.Sum(v => v.Saldo.Valor),
            conSaldo.Sum(v => v.TotalBruto.Valor),
            Cartera.DiasSinAbonar(masAntigua, ultimoAbono, hoy),
            Cartera.AbonoDeLaDeuda(masAntigua, ultimoAbono),
            conSaldo.Min(v => v.FechaAcordada));
    }

    private sealed record VentaDeCartera(Guid ClienteId, DateTime Fecha, Money TotalBruto, Money Saldo, DateOnly? FechaAcordada);
}
