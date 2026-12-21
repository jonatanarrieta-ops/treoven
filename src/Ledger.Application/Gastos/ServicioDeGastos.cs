using System.Globalization;
using Ledger.Application.Compras;
using Ledger.Application.Productos;
using Ledger.Domain.Common;
using Ledger.Domain.Compras;
using Ledger.Domain.Gastos;

namespace Ledger.Application.Gastos;

public interface IServicioDeGastos
{
    Task<ResultadoDeGastos> BuscarAsync(FiltroGastos filtro, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ListarConceptosAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken = default);

    Task<Resultado<Guid>> CrearAsync(GastoEditado datos, CancellationToken cancellationToken = default);

    Task<Resultado> EditarAsync(Guid id, GastoEditado datos, CancellationToken cancellationToken = default);

    Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default);

    // RF-GAS-04: devuelve cuántos se copiaron.
    Task<Resultado<int>> CopiarFijosDelMesAnteriorAsync(CancellationToken cancellationToken = default);
}

public sealed class ServicioDeGastos(IGastoRepository repositorio, TimeProvider reloj) : IServicioDeGastos
{
    private static readonly CultureInfo Colombia = CultureInfo.GetCultureInfo("es-CO");

    public Task<ResultadoDeGastos> BuscarAsync(FiltroGastos filtro, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filtro);
        return repositorio.BuscarAsync(
            filtro.Desde > filtro.Hasta ? filtro with { Desde = filtro.Hasta, Hasta = filtro.Desde } : filtro,
            cancellationToken);
    }

    public Task<IReadOnlyList<string>> ListarConceptosAsync(CancellationToken cancellationToken = default) =>
        repositorio.ListarConceptosAsync(cancellationToken);

    public Task<IReadOnlyList<OpcionDeLista>> ListarProveedoresAsync(CancellationToken cancellationToken = default) =>
        repositorio.ListarProveedoresAsync(cancellationToken);

    public async Task<Resultado<Guid>> CrearAsync(GastoEditado datos, CancellationToken cancellationToken = default)
    {
        var armado = await ArmarAsync(datos, cancellationToken);
        if (!armado.EsExitoso)
        {
            return Resultado.Fallo<Guid>(armado.Error!);
        }

        var creado = Gasto.Crear(armado.Valor);
        if (!creado.EsExitoso)
        {
            return Resultado.Fallo<Guid>(creado.Error!);
        }

        await repositorio.AgregarAsync([creado.Valor], cancellationToken);
        return Resultado.Exito(creado.Valor.Id);
    }

    public async Task<Resultado> EditarAsync(Guid id, GastoEditado datos, CancellationToken cancellationToken = default)
    {
        var gasto = await repositorio.ObtenerAsync(id, cancellationToken);
        if (gasto is null)
        {
            return Resultado.Fallo("El gasto no existe.");
        }

        var armado = await ArmarAsync(datos, cancellationToken);
        if (!armado.EsExitoso)
        {
            return Resultado.Fallo(armado.Error!);
        }

        var resultado = gasto.Actualizar(armado.Valor);
        if (resultado.EsExitoso)
        {
            await repositorio.ActualizarAsync(gasto, cancellationToken);
        }

        return resultado;
    }

    // Un gasto no mueve inventario ni saldos: si se registró por error se puede borrar.
    public async Task<Resultado> EliminarAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var gasto = await repositorio.ObtenerAsync(id, cancellationToken);
        if (gasto is null)
        {
            return Resultado.Fallo("El gasto no existe.");
        }

        await repositorio.EliminarAsync(gasto, cancellationToken);
        return Resultado.Exito();
    }

    // Copia al mes actual los fijos del mes anterior que todavía no estén (mismo concepto), así que repetirlo no duplica.
    public async Task<Resultado<int>> CopiarFijosDelMesAnteriorAsync(CancellationToken cancellationToken = default)
    {
        var hoy = DateOnly.FromDateTime(reloj.GetLocalNow().Date);
        var inicioDeMes = new DateOnly(hoy.Year, hoy.Month, 1);
        var inicioAnterior = inicioDeMes.AddMonths(-1);
        string mesAnterior = inicioAnterior.ToString("MMMM", Colombia);

        var anteriores = await repositorio.ListarFijosAsync(inicioAnterior, inicioDeMes.AddDays(-1), cancellationToken);
        if (anteriores.Count == 0)
        {
            return Resultado.Fallo<int>($"No hay gastos fijos en {mesAnterior} para copiar.");
        }

        var actuales = await repositorio.ListarFijosAsync(inicioDeMes, inicioDeMes.AddMonths(1).AddDays(-1), cancellationToken);
        var yaEstan = actuales.Select(g => TextoDeBusqueda.Normalizar(g.Concepto)).ToHashSet();
        var copias = anteriores
            .Where(g => !yaEstan.Contains(TextoDeBusqueda.Normalizar(g.Concepto)))
            .Select(g => g.CopiarAlMes(hoy.Year, hoy.Month))
            .ToList();
        if (copias.Count == 0)
        {
            return Resultado.Fallo<int>($"Los gastos fijos de {mesAnterior} ya están copiados en este mes.");
        }

        await repositorio.AgregarAsync(copias, cancellationToken);
        return Resultado.Exito(copias.Count);
    }

    private async Task<Resultado<DatosDeGasto>> ArmarAsync(GastoEditado datos, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(datos);

        Proveedor? proveedor = null;
        if (!string.IsNullOrWhiteSpace(datos.Proveedor))
        {
            var existente = await repositorio.BuscarProveedorAsync(TextoDeBusqueda.Normalizar(datos.Proveedor), cancellationToken);
            var obtenido = RegistroDeProveedores.ObtenerOCrear(existente, datos.Proveedor, datos.Contacto);
            if (!obtenido.EsExitoso)
            {
                return Resultado.Fallo<DatosDeGasto>(obtenido.Error!);
            }

            proveedor = obtenido.Valor;
        }

        return Resultado.Exito(new DatosDeGasto(
            datos.Tipo, datos.Concepto, datos.Fecha, Money.De(datos.Valor), proveedor, datos.Nota));
    }
}
